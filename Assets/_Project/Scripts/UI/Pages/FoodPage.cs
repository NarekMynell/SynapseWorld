using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Interaction;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Pages
{
    // Everything that can be put into the tank to eat, taste or smell, sorted by what it is to an animal.
    internal sealed class FoodPage : IDockPage
    {
        private readonly IToolbox _tools;
        private readonly IHabitatItems _items;
        private readonly List<(SubstanceDefinition Substance, Button Row)> _rows = new List<(SubstanceDefinition, Button)>();

        public FoodPage(IToolbox tools, IHabitatItems items)
        {
            _tools = tools;
            _items = items;
        }

        public int Order => 1;

        public string Name => "Food";

        public Glyph Glyph => Glyph.Food;

        public string Tip => "Food, tastes and scents to put in the tank";

        public void Build(VisualElement page)
        {
            Group(page, "Food", SubstanceFacts.IsFood, "pick, then click a place");
            Group(page, "Tastes", s => !SubstanceFacts.IsFood(s) && s.Odors.Length == 0);
            Group(page, "Scents", s => !SubstanceFacts.IsFood(s) && s.Odors.Length > 0);
        }

        public void Refresh()
        {
            foreach (var (substance, row) in _rows) Widgets.SetOn(row, _tools.Active == ToolKind.Pipette && _tools.Substance == substance);
        }

        private void Group(VisualElement page, string title, System.Predicate<SubstanceDefinition> belongs, string aside = null)
        {
            var section = Widgets.Section(page, title, aside);
            foreach (var substance in _items.Catalog)
            {
                if (!belongs(substance)) continue;
                var row = new Button(() =>
                {
                    if (_tools.Active == ToolKind.Pipette && _tools.Substance == substance) _tools.Use(ToolKind.Select);
                    else _tools.Choose(substance);
                }) { text = string.Empty, tooltip = substance.Description };
                row.AddToClassList("sw-row-button");
                row.AddToClassList("sw-row-low");
                var swatch = Widgets.Box("sw-swatch");
                var colour = substance.Color;
                colour.a = 1f;
                swatch.style.backgroundColor = colour;
                swatch.pickingMode = PickingMode.Ignore;
                row.Add(swatch);
                row.Add(Widgets.Text(substance.DisplayName, "sw-title"));
                section.Add(row);
                _rows.Add((substance, row));
            }
        }
    }
}
