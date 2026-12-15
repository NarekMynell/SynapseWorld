using SynapseWorld.Core.Mathematics;
using System.Collections.Generic;
using MessagePipe;
using SynapseWorld.Habitat.Messages;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Mechanical, acoustic and optical stimuli the experimenter applies. A tap launches a vibration that decays with
    // distance through soil (or water) and with time; a tone generator sets a steady sound field whose particle
    // velocity follows from the sound pressure level (v = p / rho c).
    internal sealed class StimulusField : IStimulusControl, IStimulusReadout, IStimulusPhysics, IOdorReleaseQueue, ISimulationStep
    {
        private const int MaxTaps = 24;
        private const int MaxPuffs = 8;
        private const float TapDecaySeconds = 0.12f;
        private const float TapLengthMillimetres = 45f;
        private const float WaterTransmission = 1.6f;
        private const float AirImpedance = 415f;
        private const float ReferencePressure = 20e-6f;

        private readonly IPublisher<HabitatTapped> _tapped;
        private readonly IHabitatLayout _layout;
        private readonly Vector4[] _taps = new Vector4[MaxTaps];
        private readonly float[] _tapAge = new float[MaxTaps];
        private readonly Vector3[] _puffOrigin = new Vector3[MaxPuffs];
        private readonly Vector3[] _puffDirection = new Vector3[MaxPuffs];
        private readonly float[] _puffAge = new float[MaxPuffs];
        private readonly float[] _puffSpeed = new float[MaxPuffs];
        private readonly Queue<(Odorant Odorant, Vector3 Position, float Amount)> _releases = new Queue<(Odorant, Vector3, float)>();
        private int _nextTap;
        private int _nextPuff;
        private Vector3 _beamOrigin;
        private Vector3 _beamDirection;
        private float _beamIrradiance;

        public StimulusField(IPublisher<HabitatTapped> tapped, IHabitatLayout layout)
        {
            _tapped = tapped;
            _layout = layout;
            for (var i = 0; i < MaxTaps; i++) _tapAge[i] = float.MaxValue;
            for (var i = 0; i < MaxPuffs; i++) _puffAge[i] = float.MaxValue;
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public bool TonePlaying { get; private set; }

        public float ToneFrequency { get; private set; } = 200f;

        public float ToneDecibels { get; private set; } = 70f;

        public bool HeatProbeActive { get; private set; }

        public Vector3 HeatProbePosition { get; private set; }

        public float HeatProbeTemperature { get; private set; } = 35f;

        public bool LightBeamActive { get; private set; }

        public void Advance(float seconds)
        {
            for (var i = 0; i < MaxTaps; i++) if (_tapAge[i] < float.MaxValue) _tapAge[i] += seconds;
            for (var i = 0; i < MaxPuffs; i++) if (_puffAge[i] < float.MaxValue) _puffAge[i] += seconds;
        }

        public void Tap(Vector3 position, float strength)
        {
            _taps[_nextTap] = new Vector4(position.x, position.y, position.z, strength);
            _tapAge[_nextTap] = 0f;
            _nextTap = (_nextTap + 1) % MaxTaps;
            var bounds = _layout.Interior;
            var onGlass = Mathf.Abs(Mathf.Abs(position.x) - bounds.extents.x) < 3f || Mathf.Abs(Mathf.Abs(position.z) - bounds.extents.z) < 3f;
            _tapped.Publish(new HabitatTapped(position, strength, onGlass));
        }

        public void SetTone(float frequency, float decibels, bool playing)
        {
            ToneFrequency = Mathf.Clamp(frequency, 5f, 40000f);
            ToneDecibels = Mathf.Clamp(decibels, 0f, 120f);
            TonePlaying = playing;
        }

        public void SetHeatProbe(bool active, Vector3 position, float temperature)
        {
            HeatProbeActive = active;
            HeatProbePosition = position;
            HeatProbeTemperature = Mathf.Clamp(temperature, -5f, 60f);
        }

        public void SetLightBeam(bool active, Vector3 origin, Vector3 direction, float irradiance)
        {
            LightBeamActive = active;
            _beamOrigin = origin;
            _beamDirection = direction.normalized;
            _beamIrradiance = irradiance;
        }

        public void AirPuff(Vector3 origin, Vector3 direction, float speed)
        {
            _puffOrigin[_nextPuff] = origin;
            _puffDirection[_nextPuff] = direction.normalized;
            _puffSpeed[_nextPuff] = speed;
            _puffAge[_nextPuff] = 0f;
            _nextPuff = (_nextPuff + 1) % MaxPuffs;
        }

        public void ReleaseOdor(Odorant odorant, Vector3 position, float amount) => _releases.Enqueue((odorant, position, amount));

        public bool TryTake(out Odorant odorant, out Vector3 position, out float amount)
        {
            if (_releases.Count == 0)
            {
                odorant = default;
                position = default;
                amount = 0f;
                return false;
            }

            (odorant, position, amount) = _releases.Dequeue();
            return true;
        }

        // Substrate or water vibration velocity, mm/s.
        public float Vibration(Vector3 position, bool submerged)
        {
            var total = 0f;
            for (var i = 0; i < MaxTaps; i++)
            {
                if (_tapAge[i] > 1f) continue;
                var tap = _taps[i];
                var distance = Vector3.Distance(position, new Vector3(tap.x, tap.y, tap.z));
                total += tap.w * 40f * Mathf.Exp(-distance / TapLengthMillimetres) * Mathf.Exp(-_tapAge[i] / TapDecaySeconds);
            }

            if (TonePlaying && ToneFrequency < 1000f) total += SoundVelocity() * 0.05f;
            return submerged ? total * WaterTransmission : total;
        }

        public float SoundVelocity()
        {
            if (!TonePlaying) return 0f;
            var pressure = ReferencePressure * Mathf.Pow(10f, ToneDecibels / 20f);
            return pressure / AirImpedance * 1000f;
        }

        public Vector3 Airflow(Vector3 position)
        {
            var flow = Vector3.zero;
            for (var i = 0; i < MaxPuffs; i++)
            {
                if (_puffAge[i] > 0.6f) continue;
                var offset = position - _puffOrigin[i];
                var along = Vector3.Dot(offset, _puffDirection[i]);
                if (along < 0f) continue;
                var across = (offset - _puffDirection[i] * along).magnitude;
                var width = 4f + along * 0.2f;
                var arrival = Mathf.Clamp01(1f - Mathf.Abs(_puffAge[i] * _puffSpeed[i] - along) / (width * 4f));
                flow += _puffDirection[i] * _puffSpeed[i] * arrival * Mathf.Exp(-across * across / (width * width)) * Mathf.Exp(-along / 150f);
            }

            return flow;
        }

        public bool BeamIrradiance(Vector3 position, out float irradiance, out Vector3 toSource)
        {
            irradiance = 0f;
            toSource = Vector3.up;
            if (!LightBeamActive) return false;
            var offset = position - _beamOrigin;
            var along = Vector3.Dot(offset, _beamDirection);
            if (along <= 0f) return false;
            var cosine = along / Mathf.Max(offset.magnitude, 1e-4f);
            var cone = Curves.Smoothstep(0.955f, 0.985f, cosine);
            irradiance = _beamIrradiance * cone;
            toSource = -offset.normalized;
            return irradiance > 0f;
        }
    }
}
