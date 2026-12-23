using SynapseWorld.Organisms.Configs;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Elements
{
    internal static class Glyphs
    {
        public static VisualElement For(SpeciesKind kind) => new GlyphElement(kind switch
        {
            SpeciesKind.Nematode => Glyph.Nematode,
            SpeciesKind.NematodeMale => Glyph.Nematode,
            SpeciesKind.Fly => Glyph.Fly,
            SpeciesKind.FlyMale => Glyph.Fly,
            SpeciesKind.Ascidian => Glyph.Ascidian,
            _ => Glyph.Annelid,
        }, true);
    }
}
