using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismMaterials
    {
        Material Worm { get; }

        Material Larva { get; }

        Material Wing { get; }

        Material FlyThorax { get; }

        Material FlyAbdomen { get; }

        Material FlyLeg { get; }

        Material FlyEye { get; }

        Material Pigment { get; }

        Material Lipid { get; }
    }
}
