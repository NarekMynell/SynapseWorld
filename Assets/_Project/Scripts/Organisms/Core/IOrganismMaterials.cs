using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismMaterials
    {
        Material Worm { get; }

        Material WormMale { get; }

        Material FlyCuticle { get; }

        Material FlyEye { get; }

        Material Wing { get; }

        // Skin of the sea squirt larva, and the clear tunic over it.
        Material Larva { get; }

        Material Tunic { get; }

        Material Notochord { get; }

        // Skin of the ragworm larva.
        Material AnnelidSkin { get; }

        Material Cilia { get; }

        Material Chaeta { get; }

        Material Eyecup { get; }

        // Yolk and gut of both larvae.
        Material Yolk { get; }

        Material Lipid { get; }

        // The shell of a worm's egg.
        Material Egg { get; }

        Material FlyEgg { get; }

        // Melanin.
        Material Pigment { get; }
    }
}
