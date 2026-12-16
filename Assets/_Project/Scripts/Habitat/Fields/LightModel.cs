using SynapseWorld.Core.Mathematics;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Irradiance reaching a point: the overhead lamp (shadowed by leaves, rocks and items, found by a ray toward the
    // lamp), diffuse skylight, the experimenter's light beam, and attenuation with depth under water.
    internal sealed class LightModel : ILightModel
    {
        private const float DiffuseFraction = 0.14f;
        private const float ShadowTransmission = 0.08f;
        private const float RayLength = 400f;

        private readonly HabitatConfig _config;
        private readonly IClimateReadout _climate;
        private readonly IStimulusPhysics _stimuli;
        private readonly IHabitatLayout _layout;
        private readonly int _occluders;

        public LightModel(HabitatConfig config, IClimateReadout climate, IStimulusPhysics stimuli, IHabitatLayout layout)
        {
            _config = config;
            _climate = climate;
            _stimuli = stimuli;
            _layout = layout;
            _occluders = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Foliage);
        }

        public float Daylight
        {
            get
            {
                var state = _climate.State;
                if (!state.DayNightCycle) return 1f;
                var sun = Mathf.Sin((state.TimeOfDay - 6f) / 12f * Mathf.PI);
                return Mathf.Max(0.004f, Curves.Smoothstep(-0.05f, 0.35f, sun));
            }
        }

        public LightSample Sample(Vector3 position)
        {
            var state = _climate.State;
            var toLamp = -_config.LampDirection;
            var lit = Physics.Raycast(position + toLamp * 0.2f, toLamp, RayLength, _occluders, QueryTriggerInteraction.Ignore) ? ShadowTransmission : 1f;
            var lamp = _config.LampIrradiance * state.LightLevel * Daylight;
            var direct = lamp * lit * (1f - DiffuseFraction);
            var diffuse = lamp * DiffuseFraction + 0.4f;

            var total = state.Ultraviolet + state.Blue + state.Green + state.Red;
            var norm = total > 1e-4f ? 1f / total : 0f;
            var uv = (direct + diffuse) * state.Ultraviolet * norm;
            var blue = (direct + diffuse) * state.Blue * norm;
            var green = (direct + diffuse) * state.Green * norm;
            var red = (direct + diffuse) * state.Red * norm;
            var direction = toLamp;

            if (_stimuli.BeamIrradiance(position, out var beam, out var toBeam) &&
                !Physics.Raycast(position + toBeam * 0.2f, toBeam, RayLength, _occluders, QueryTriggerInteraction.Ignore))
            {
                uv += beam * 0.02f;
                blue += beam * 0.34f;
                green += beam * 0.42f;
                red += beam * 0.22f;
                direction = Vector3.Slerp(direction, toBeam, beam / (beam + direct + 1e-3f)).normalized;
            }

            if (_layout.IsSubmerged(position))
            {
                // Absorption per mm of coastal seawater, highest in the ultraviolet (dissolved organics) and the red.
                var depth = _layout.WaterLevel - position.y;
                uv *= Mathf.Exp(-depth * 0.012f);
                blue *= Mathf.Exp(-depth * 0.003f);
                green *= Mathf.Exp(-depth * 0.002f);
                red *= Mathf.Exp(-depth * 0.006f);
            }

            return new LightSample(uv, blue, green, red, direction);
        }
    }
}
