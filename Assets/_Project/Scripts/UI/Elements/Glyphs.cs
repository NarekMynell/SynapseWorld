using SynapseWorld.Organisms.Configs;

namespace SynapseWorld.UI.Elements
{
    internal static class Glyphs
    {
        public static GlyphElement For(SpeciesKind kind) => new GlyphElement(kind switch
        {
            SpeciesKind.Nematode => Glyph.Nematode,
            SpeciesKind.Fly => Glyph.Fly,
            SpeciesKind.Ascidian => Glyph.Ascidian,
            _ => Glyph.Annelid,
        }, true);
    }
}
