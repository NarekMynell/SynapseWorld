using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IStimulusReadout
    {
        bool TonePlaying { get; }

        float ToneFrequency { get; }

        float ToneDecibels { get; }

        bool HeatProbeActive { get; }

        Vector3 HeatProbePosition { get; }

        float HeatProbeTemperature { get; }

        bool LightBeamActive { get; }

        Vector3 LightBeamTarget { get; }

        float LightBeamIrradiance { get; }
    }
}
