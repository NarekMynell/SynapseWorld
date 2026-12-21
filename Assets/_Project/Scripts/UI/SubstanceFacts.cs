using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Habitat.Configs;

namespace SynapseWorld.UI
{
    // What a substance is to the sense organs of the animals here: which receptors it excites.
    internal static class SubstanceFacts
    {
        public static bool IsFood(SubstanceDefinition s) => s.Nutrition > 0f;

        public static List<(string Name, string Value)> Of(SubstanceDefinition s)
        {
            var facts = new List<(string, string)>();
            if (s.Sugar >= 20f) facts.Add(("Sweet", "fly Gr64f taste neurons"));
            if (s.Bitter > 0f) facts.Add(("Bitter", "fly Gr66a, worm ASH"));
            if (s.Salt > 0f) facts.Add(("Salty", "fly Ir76b, worm ASE"));
            if (s.Bacteria > 0.5f) facts.Add(("Lawn", "worm CEP, ADE, PDE"));
            if (s.Sugar < 20f && s.Water > 0.95f && s.Odors.Length == 0) facts.Add(("Water", "fly ppk28"));
            foreach (var odour in s.Odors)
            {
                if (facts.Count >= 4) break;
                facts.Add((OdorantInfo.Label(odour.Odorant), Receptors(odour.Odorant)));
            }

            return facts;
        }

        private static string Receptors(Odorant odorant) => odorant switch
        {
            Odorant.SexPheromone => "male worm AWA (SRD-1)",
            Odorant.Ethanol => "fly Or42b, weakly",
            Odorant.AceticAcid => "fly Ir75a, Ir64a",
            Odorant.EthylAcetate => "fly Or42b, Or59b",
            Odorant.IsoamylAcetate => "fly Or47a, Or22a",
            Odorant.Diacetyl => "worm AWA, fly Or92a",
            Odorant.Geosmin => "fly Or56a",
            Odorant.Benzaldehyde => "worm AWC, fly Or10a",
            Odorant.Hexenal => "fly Or7a",
            Odorant.EthylButyrate => "fly Or22a, Or43b",
            Odorant.Ammonia => "fly Ir92a",
            Odorant.Phenylacetaldehyde => "fly Ir84a",
            Odorant.IsoamylAlcohol => "worm AWC",
            Odorant.Nonanone => "worm AWB",
            _ => "fly Gr21a and Gr63a, worm BAG",
        };
    }
}
