namespace SynapseWorld.Habitat
{
    public static class OdorantInfo
    {
        public const int Count = 15;

        // Diffusion coefficients in air, mm^2/s (Fuller method estimates; CO2 measured).
        public static float Diffusivity(Odorant odorant) => odorant switch
        {
            Odorant.CarbonDioxide => 16f,
            Odorant.Ammonia => 22f,
            Odorant.Ethanol => 12f,
            Odorant.AceticAcid => 12f,
            Odorant.Diacetyl => 9f,
            Odorant.Geosmin => 5f,
            Odorant.SexPheromone => 6f,
            _ => 7f,
        };

        public static string Label(Odorant odorant) => odorant switch
        {
            Odorant.Ethanol => "Ethanol",
            Odorant.AceticAcid => "Acetic acid",
            Odorant.EthylAcetate => "Ethyl acetate",
            Odorant.IsoamylAcetate => "Isoamyl acetate",
            Odorant.Diacetyl => "Diacetyl",
            Odorant.Geosmin => "Geosmin",
            Odorant.Benzaldehyde => "Benzaldehyde",
            Odorant.Hexenal => "trans-2-Hexenal",
            Odorant.EthylButyrate => "Ethyl butyrate",
            Odorant.Ammonia => "Ammonia",
            Odorant.Phenylacetaldehyde => "Phenylacetaldehyde",
            Odorant.IsoamylAlcohol => "Isoamyl alcohol",
            Odorant.Nonanone => "2-Nonanone",
            Odorant.SexPheromone => "Worm sex pheromone",
            _ => "CO2",
        };
    }
}
