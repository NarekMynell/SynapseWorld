using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface IPheromoneField
    {
        // Ascaroside dissolved in the water of the ground under the point, nM.
        float Concentration(Vector3 position);
    }
}
