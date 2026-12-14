using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface IAirField
    {
        float Odor(Odorant odorant, Vector3 position);

        float Temperature(Vector3 position);

        float Humidity(Vector3 position);

        void Inject(Odorant odorant, Vector3 position, float amount);
    }
}
