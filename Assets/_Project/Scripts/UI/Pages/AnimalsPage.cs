using System;
using System.Collections.Generic;
using MessagePipe;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Messages;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Pages
{
    // Who is in the tank, and who can be added. A click on an animal goes to it; a click on a kind puts one in the hand.
    internal sealed class AnimalsPage : IDockPage, IDisposable
    {
        private const float DragThreshold = 6f;

        private readonly IOrganismSpawner _spawner;
        private readonly IOrganismRegistry _registry;
        private readonly IPlacement _placement;
        private readonly ISelection _selection;
        private readonly IRemoval _removal;
        private readonly ICameraRig _rig;
        private readonly ISubscriber<OrganismAdded> _added;
        private readonly ISubscriber<OrganismRemoved> _removed;
        private readonly List<(IOrganism Animal, VisualElement Row, Label State)> _rows = new List<(IOrganism, VisualElement, Label)>();
        private readonly List<(SpeciesDefinition Species, Button Card)> _cards = new List<(SpeciesDefinition, Button)>();
        private IDisposable _subscriptions;
        private VisualElement _list;
        private ScrollView _scroll;
        private SpeciesDefinition _pressed;
        private Vector2 _pressedAt;
        private bool _stale = true;

        public AnimalsPage(IOrganismSpawner spawner, IOrganismRegistry registry, IPlacement placement, ISelection selection, IRemoval removal, ICameraRig rig,
            ISubscriber<OrganismAdded> added, ISubscriber<OrganismRemoved> removed)
        {
            _spawner = spawner;
            _registry = registry;
            _placement = placement;
            _selection = selection;
            _removal = removal;
            _rig = rig;
            _added = added;
            _removed = removed;
        }

        public int Order => 0;

        public string Name => "Animals";

        public Glyph Glyph => Glyph.Fly;

        public string Tip => "Go to an animal, or add one";

        public void Build(VisualElement page)
        {
            var here = Widgets.Section(page, "In the tank", "click to go there");
            _list = Widgets.Box("sw-list");
            here.Add(_list);

            var add = Widgets.Section(page, "Add another", "pick, then click a place");
            var cards = Widgets.Box("sw-cards");
            foreach (var species in _spawner.Species) cards.Add(Card(species));
            add.Add(cards);

            var bag = DisposableBag.CreateBuilder();
            _added.Subscribe(_ => _stale = true).AddTo(bag);
            _removed.Subscribe(_ => _stale = true).AddTo(bag);
            _subscriptions = bag.Build();
        }

        public void Refresh()
        {
            if (_stale) Relist();
            ShowRows();
            foreach (var (animal, row, state) in _rows)
            {
                if (!row.visible) continue;
                state.text = animal.Behaviour;
                Widgets.SetOn(row, _rig.Followed == animal || _selection.Selected == animal);
            }

            foreach (var (species, card) in _cards) Widgets.SetOn(card, _placement.Armed == species);
        }

        public void Dispose() => _subscriptions?.Dispose();

        // The rows scrolled out of sight keep their place and are not drawn: a hundred of them cost more than the tank's floor.
        private void ShowRows()
        {
            if (_scroll == null)
            {
                _scroll = _list.GetFirstAncestorOfType<ScrollView>();
                if (_scroll == null) return;
                _scroll.verticalScroller.valueChanged += _ => ShowRows();
            }

            var window = _scroll.contentViewport.worldBound;
            foreach (var (_, row, _) in _rows)
            {
                var place = row.worldBound;
                var laidOut = place.height > 0f && window.height > 0f;
                row.visible = !laidOut || place.yMax > window.yMin && place.yMin < window.yMax;
            }
        }

        private void Relist()
        {
            _stale = false;
            _rows.Clear();
            _list.Clear();
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++) _list.Add(Row(organisms[i]));
            if (organisms.Count == 0) _list.Add(Widgets.Text("The tank is empty.", "sw-hint"));
        }

        private VisualElement Row(IOrganism animal)
        {
            var row = new Button(() =>
            {
                _selection.Select(animal);
                _rig.Follow(animal);
            }) { text = string.Empty };
            row.AddToClassList("sw-row-button");
            var icon = Glyphs.For(animal.Species.Kind);
            icon.style.color = animal.Species.Accent;
            row.Add(icon);
            var text = Widgets.Box("sw-row-text");
            text.pickingMode = PickingMode.Ignore;
            text.Add(Widgets.Text(animal.Label, "sw-title"));
            var state = Widgets.Text(animal.Behaviour, "sw-small");
            text.Add(state);
            row.Add(text);
            row.Add(Widgets.Button(Glyph.Remove, null, "Take out of the tank", () => _removal.Remove(animal), "sw-flat", "sw-danger", "sw-on-hover"));
            _rows.Add((animal, row, state));
            return row;
        }

        // A click puts the kind in the hand; a drag carries one straight into the tank.
        private VisualElement Card(SpeciesDefinition species)
        {
            var card = new Button { text = string.Empty, tooltip = species.Summary };
            card.AddToClassList("sw-card");
            var icon = Glyphs.For(species.Kind);
            icon.style.color = species.Accent;
            card.Add(icon);
            card.Add(Widgets.Text(species.CommonName, "sw-title"));
            card.Add(Widgets.Text(species.Habitat == HabitatNeed.Seawater ? "lives in the pool" : "lives on land", "sw-small"));
            card.clicked += () =>
            {
                if (_placement.Armed == species) _placement.Cancel();
                else _placement.Arm(species, false);
            };
            card.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                _pressed = species;
                _pressedAt = e.position;
            }, TrickleDown.TrickleDown);
            card.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_pressed != species || (e.pressedButtons & 1) == 0 || ((Vector2)e.position - _pressedAt).magnitude < DragThreshold) return;
                _pressed = null;
                card.ReleasePointer(e.pointerId);
                _placement.Arm(species, true);
            }, TrickleDown.TrickleDown);
            _cards.Add((species, card));
            return card;
        }
    }
}
