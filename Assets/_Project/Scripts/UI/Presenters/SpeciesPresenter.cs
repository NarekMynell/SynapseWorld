using System.Collections.Generic;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // One card per species. Drag a card into the habitat, or click it and then click where the animal should go
    // (shift-click places several).
    internal sealed class SpeciesPresenter : IStartable, ITickable
    {
        private const float DragThreshold = 6f;

        private readonly IUiLayout _layout;
        private readonly IOrganismSpawner _spawner;
        private readonly IOrganismRegistry _registry;
        private readonly IPlacement _placement;
        private readonly List<(SpeciesDefinition Species, VisualElement Card, Label Count)> _cards = new List<(SpeciesDefinition, VisualElement, Label)>();
        private Vector2 _pressedAt;
        private SpeciesDefinition _pressed;
        private float _refresh;

        public SpeciesPresenter(IUiLayout layout, IOrganismSpawner spawner, IOrganismRegistry registry, IPlacement placement)
        {
            _layout = layout;
            _spawner = spawner;
            _registry = registry;
            _placement = placement;
        }

        public void Start()
        {
            var rail = _layout.Rail;
            var header = Widgets.Box("sw-rail-header");
            header.Add(Widgets.Text("ORGANISMS", "sw-caps"));
            header.Add(Widgets.Text("connectome", "sw-caps"));
            rail.Add(header);
            foreach (var species in _spawner.Species) rail.Add(Card(species));
            rail.Add(Widgets.Text("Drag a card into the habitat, or click it and then the spot. Larvae of Ciona and Platynereis live in the seawater pool.", "sw-hint"));
        }

        public void Tick()
        {
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            foreach (var (species, card, count) in _cards)
            {
                var n = _registry.Count(species);
                count.text = n > 0 ? $"×{n}" : string.Empty;
                card.EnableInClassList("sw-armed", _placement.Armed == species);
            }
        }

        private VisualElement Card(SpeciesDefinition species)
        {
            var card = Widgets.Box("sw-card");
            card.tooltip = species.Summary;
            var icon = new GlyphElement(species.Kind switch
            {
                SpeciesKind.Nematode => Glyph.Nematode,
                SpeciesKind.Fly => Glyph.Fly,
                SpeciesKind.Ascidian => Glyph.Ascidian,
                _ => Glyph.Annelid,
            }, true);
            icon.style.color = species.Accent;
            card.Add(icon);
            var text = Widgets.Box("sw-card-text");
            text.Add(Widgets.Text(species.ScientificName, "sw-card-latin"));
            text.Add(Widgets.Text($"{species.CommonName} · {species.ConnectomeCitation}", "sw-card-meta"));
            card.Add(text);
            var count = Widgets.Text(string.Empty, "sw-card-count", "sw-mono");
            card.Add(count);
            _cards.Add((species, card, count));

            card.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                _pressed = species;
                _pressedAt = e.position;
                card.CapturePointer(e.pointerId);
            });
            card.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_pressed != species || !card.HasPointerCapture(e.pointerId)) return;
                if (((Vector2)e.position - _pressedAt).magnitude < DragThreshold) return;
                card.ReleasePointer(e.pointerId);
                _placement.Arm(species, true);
                _pressed = null;
            });
            card.RegisterCallback<PointerUpEvent>(e =>
            {
                if (card.HasPointerCapture(e.pointerId)) card.ReleasePointer(e.pointerId);
                if (_pressed != species) return;
                _pressed = null;
                if (_placement.Armed == species) _placement.Cancel();
                else _placement.Arm(species, false);
            });
            return card;
        }
    }
}
