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
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The animals in the tank, listed under their species. A species row adds animals: press + and click in the tank,
    // or drag the row into it. An animal row selects that animal; its two buttons fly the camera to it and remove it.
    internal sealed class RosterPresenter : IStartable, ITickable, IDisposable
    {
        private const float DragThreshold = 6f;

        private readonly IUiLayout _layout;
        private readonly IOrganismSpawner _spawner;
        private readonly IOrganismRegistry _registry;
        private readonly IPlacement _placement;
        private readonly ISelection _selection;
        private readonly ICameraRig _rig;
        private readonly IMarkers _markers;
        private readonly ISubscriber<OrganismAdded> _added;
        private readonly ISubscriber<OrganismRemoved> _removed;
        private readonly List<Block> _blocks = new List<Block>();
        private readonly List<Row> _rows = new List<Row>();
        private IDisposable _subscriptions;
        private Label _total;
        private Vector2 _pressedAt;
        private SpeciesDefinition _pressed;
        private bool _stale = true;
        private float _refresh;

        public RosterPresenter(IUiLayout layout, IOrganismSpawner spawner, IOrganismRegistry registry, IPlacement placement, ISelection selection,
            ICameraRig rig, IMarkers markers, ISubscriber<OrganismAdded> added, ISubscriber<OrganismRemoved> removed)
        {
            _layout = layout;
            _spawner = spawner;
            _registry = registry;
            _placement = placement;
            _selection = selection;
            _rig = rig;
            _markers = markers;
            _added = added;
            _removed = removed;
        }

        public void Start()
        {
            var side = _layout.Side;
            var head = Widgets.Box("sw-head");
            head.Add(Widgets.Text("ANIMALS IN THE TANK", "sw-caps"));
            _total = Widgets.Text("0", "sw-mono");
            head.Add(_total);
            side.Add(head);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("sw-scroll");
            side.Add(scroll);
            foreach (var species in _spawner.Species) scroll.Add(Build(species));

            var foot = Widgets.Box("sw-side-foot");
            foot.Add(Widgets.Text("Drag a species into the tank, or press + and click where it should go. Shift keeps adding. The two larvae live in the seawater pool.", "sw-hint"));
            side.Add(foot);

            var bag = DisposableBag.CreateBuilder();
            _added.Subscribe(_ => _stale = true).AddTo(bag);
            _removed.Subscribe(_ => _stale = true).AddTo(bag);
            _subscriptions = bag.Build();
        }

        public void Tick()
        {
            if (_stale) Relist();
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.2f;
            foreach (var block in _blocks) block.Header.EnableInClassList("sw-armed", _placement.Armed == block.Species);
            foreach (var row in _rows)
            {
                row.State.text = row.Organism.Behaviour;
                Widgets.SetOn(row.Element, _selection.Selected == row.Organism);
            }
        }

        public void Dispose() => _subscriptions?.Dispose();

        private VisualElement Build(SpeciesDefinition species)
        {
            var block = Widgets.Box();
            var header = Widgets.Box("sw-species");
            header.tooltip = species.Summary;
            var icon = new GlyphElement(species.Kind switch
            {
                SpeciesKind.Nematode => Glyph.Nematode,
                SpeciesKind.Fly => Glyph.Fly,
                SpeciesKind.Ascidian => Glyph.Ascidian,
                _ => Glyph.Annelid,
            }, true);
            icon.style.color = species.Accent;
            header.Add(icon);
            var text = Widgets.Box("sw-species-text");
            text.Add(Widgets.Text(species.ScientificName, "sw-species-latin"));
            text.Add(Widgets.Text($"{species.CommonName} · {species.Stage}", "sw-card-meta"));
            header.Add(text);
            var count = Widgets.Text("0", "sw-species-count");
            header.Add(count);
            header.Add(Widgets.Button(null, "+", $"Add a {species.CommonName.ToLowerInvariant()}: then click in the tank", () => Arm(species)));
            header.Q<Button>().Q<Label>().style.marginLeft = 0;
            block.Add(header);
            var list = Widgets.Box("sw-animals");
            block.Add(list);
            _blocks.Add(new Block(species, header, count, list));

            header.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                _pressed = species;
                _pressedAt = e.position;
            });
            header.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_pressed != species || (e.pressedButtons & 1) == 0) return;
                if (((Vector2)e.position - _pressedAt).magnitude < DragThreshold) return;
                _pressed = null;
                _placement.Arm(species, true);
            });
            header.RegisterCallback<PointerUpEvent>(_ => _pressed = null);
            return block;
        }

        private void Arm(SpeciesDefinition species)
        {
            if (_placement.Armed == species) _placement.Cancel();
            else _placement.Arm(species, false);
        }

        private void Relist()
        {
            _stale = false;
            _rows.Clear();
            var organisms = _registry.Organisms;
            _total.text = organisms.Count.ToString();
            foreach (var block in _blocks)
            {
                block.List.Clear();
                var n = 0;
                for (var i = 0; i < organisms.Count; i++)
                {
                    if (organisms[i].Species != block.Species) continue;
                    block.List.Add(Item(organisms[i]));
                    n++;
                }

                block.Count.text = n.ToString();
                if (n == 0) block.List.Add(Widgets.Text("none in the tank", "sw-none"));
            }
        }

        private VisualElement Item(IOrganism organism)
        {
            var row = Widgets.Box("sw-item");
            var dot = Widgets.Box("sw-item-dot");
            dot.style.backgroundColor = organism.Species.Accent;
            row.Add(dot);
            row.Add(Widgets.Text(organism.Label, "sw-item-name"));
            var state = Widgets.Text(organism.Behaviour, "sw-item-state");
            row.Add(state);
            row.Add(Widgets.Button(Glyph.Follow, null, "Pin the camera to this animal", () =>
            {
                _selection.Select(organism);
                _rig.Follow(organism);
            }, "sw-flat"));
            row.Add(Widgets.Button(Glyph.Remove, null, "Remove this animal from the tank", () => _spawner.Despawn(organism), "sw-flat", "sw-danger"));
            row.RegisterCallback<PointerEnterEvent>(_ => _markers.Point(organism));
            row.RegisterCallback<PointerLeaveEvent>(_ => _markers.Point(null));
            row.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is Button) return;
                _selection.Select(organism);
                _markers.Highlight(organism);
                _rig.Attend(organism);
                if (e.clickCount >= 2) _rig.Follow(organism);
            });
            _rows.Add(new Row(organism, row, state));
            return row;
        }

        private readonly struct Block
        {
            public Block(SpeciesDefinition species, VisualElement header, Label count, VisualElement list)
            {
                Species = species;
                Header = header;
                Count = count;
                List = list;
            }

            public SpeciesDefinition Species { get; }

            public VisualElement Header { get; }

            public Label Count { get; }

            public VisualElement List { get; }
        }

        private readonly struct Row
        {
            public Row(IOrganism organism, VisualElement element, Label state)
            {
                Organism = organism;
                Element = element;
                State = state;
            }

            public IOrganism Organism { get; }

            public VisualElement Element { get; }

            public Label State { get; }
        }
    }
}
