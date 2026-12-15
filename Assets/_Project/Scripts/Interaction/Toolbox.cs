using System;
using SynapseWorld.Habitat;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal sealed class Toolbox : IToolbox
    {
        public Toolbox(IHabitatItems items)
        {
            if (items.Catalog.Count > 0) Substance = items.Catalog[0];
        }

        public event Action Changed;

        public ToolKind Active { get; private set; }

        public SubstanceDefinition Substance { get; private set; }

        public float TouchForce { get; private set; } = 0.35f;

        public float ProbeTemperature { get; private set; } = 34f;

        public float BeamIrradiance { get; private set; } = 300f;

        public void Use(ToolKind tool)
        {
            if (Active == tool) return;
            Active = tool;
            Changed?.Invoke();
        }

        public void Choose(SubstanceDefinition substance)
        {
            Substance = substance;
            Active = ToolKind.Pipette;
            Changed?.Invoke();
        }

        public void Configure(float touchForce, float probeTemperature, float beamIrradiance)
        {
            TouchForce = Mathf.Clamp01(touchForce);
            ProbeTemperature = Mathf.Clamp(probeTemperature, -5f, 60f);
            BeamIrradiance = Mathf.Clamp(beamIrradiance, 0f, 2000f);
            Changed?.Invoke();
        }
    }
}
