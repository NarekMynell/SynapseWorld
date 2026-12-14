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

        void Consume(float fraction);
    }
}
