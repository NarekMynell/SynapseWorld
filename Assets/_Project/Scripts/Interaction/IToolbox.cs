using System;
using SynapseWorld.Habitat.Configs;

namespace SynapseWorld.Interaction
{
    public interface IToolbox
    {
        event Action Changed;

        ToolKind Active { get; }

        SubstanceDefinition Substance { get; }

        // 0..1; above 0.55 a harsh poke.
        float TouchForce { get; }

        float ProbeTemperature { get; }

        float BeamIrradiance { get; }

        void Use(ToolKind tool);

        void Choose(SubstanceDefinition substance);

        void Configure(float touchForce, float probeTemperature, float beamIrradiance);
    }
}
