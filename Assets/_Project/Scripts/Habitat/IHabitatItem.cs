using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IHabitatItem
    {
        int Id { get; }

        SubstanceDefinition Substance { get; }

        Vector3 Position { get; }

        Vector3 Normal { get; }

        // Remaining fraction 0..1.
        float Amount { get; }

        // From a point to the item's surface, millimetres; zero where the point touches it or is inside.
        float DistanceTo(Vector3 point);

        void Consume(float fraction);
    }
}
