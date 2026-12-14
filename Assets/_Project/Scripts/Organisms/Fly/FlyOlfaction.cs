using SynapseWorld.Habitat;

namespace SynapseWorld.Organisms.Fly
{
    // Odour tuning of antennal-lobe glomeruli (receptor in brackets), normalised 0..1, compiled from DoOR 2.0
    // (Münch & Galizia 2016) and Hallem & Carlson (2006) for the odorants the habitat produces.
    public static class FlyOlfaction
    {
        public static float Tuning(string glomerulus, Odorant odorant) => (glomerulus, odorant) switch
        {
            ("DM1", Odorant.EthylAcetate) => 1.0f,       // Or42b
            ("DM1", Odorant.EthylButyrate) => 0.6f,
            ("DM1", Odorant.IsoamylAcetate) => 0.4f,
            ("DM1", Odorant.Ethanol) => 0.15f,
            ("DM2", Odorant.EthylButyrate) => 1.0f,      // Or22a
            ("DM2", Odorant.IsoamylAcetate) => 0.8f,
            ("DM2", Odorant.EthylAcetate) => 0.3f,
            ("DM3", Odorant.IsoamylAcetate) => 0.9f,     // Or47a
            ("DM3", Odorant.EthylButyrate) => 0.4f,
            ("DM4", Odorant.EthylAcetate) => 0.9f,       // Or59b
            ("DM4", Odorant.EthylButyrate) => 0.3f,
            ("DM5", Odorant.EthylButyrate) => 0.4f,      // Or85a
            ("DM6", Odorant.EthylButyrate) => 0.5f,      // Or67a
            ("DM6", Odorant.IsoamylAcetate) => 0.4f,
            ("VM2", Odorant.EthylButyrate) => 0.8f,      // Or43b
            ("VM2", Odorant.EthylAcetate) => 0.4f,
            ("VM2", Odorant.Ethanol) => 0.1f,
            ("VA2", Odorant.Diacetyl) => 1.0f,           // Or92a
            ("VA3", Odorant.Benzaldehyde) => 0.4f,       // Or67b
            ("DL1", Odorant.Benzaldehyde) => 0.5f,       // Or10a
            ("DL5", Odorant.Hexenal) => 1.0f,            // Or7a
            ("DM2", Odorant.Hexenal) => 0.3f,
            ("DA2", Odorant.Geosmin) => 1.0f,            // Or56a
            ("V", Odorant.CarbonDioxide) => 1.0f,        // Gr21a/Gr63a
            ("DP1l", Odorant.AceticAcid) => 1.0f,        // Ir75a
            ("DP1m", Odorant.AceticAcid) => 0.8f,        // Ir64a
            ("DC4", Odorant.AceticAcid) => 0.8f,         // Ir64a
            ("DL2d", Odorant.AceticAcid) => 0.3f,        // Ir75b/c
            ("DL2v", Odorant.AceticAcid) => 0.3f,
            ("VM1", Odorant.Ammonia) => 1.0f,            // Ir92a
            ("VC5", Odorant.Ammonia) => 0.6f,            // Ir41a
            ("VL2a", Odorant.Phenylacetaldehyde) => 1.0f, // Ir84a
            ("VM7d", Odorant.IsoamylAcetate) => 0.3f,    // Or42a
            _ => 0f,
        };

        // Concentration giving half the maximal response, ppm above ambient.
        public static float HalfResponse(Odorant odorant) => odorant == Odorant.CarbonDioxide ? 1500f : 0.25f;
    }
}
