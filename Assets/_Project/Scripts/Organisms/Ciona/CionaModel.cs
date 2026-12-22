using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;
using Random = System.Random;

namespace SynapseWorld.Organisms.Ciona
{
    // Ciona intestinalis swimming larva. The CNS connectome runs as a spiking network with background synaptic noise.
    // Ocellus photoreceptors are ciliary and hyperpolarise to light, so dimming raises their output (Kourakis et al.
    // 2019); antenna cells read the otolith's pull (gravity); papillae and epidermal neurons sense touch and water
    // vibration. The motor ganglion's left and right motor neurons drive the tail; its swimming rhythm (Nishino et al.
    // 2010) is represented by a half-centre oscillator that runs while motor-ganglion output stays high.
    internal sealed class CionaModel : IOrganismModel, ICionaPose
    {
        private const float TailBeatHz = 22f;
        private const float TailSwing = 1.5f;
        private const float SwimSpeed = 4f;
        private const float BodyRadius = 0.2f;
        private const float BodyReach = 0.45f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly SpeciesDefinition _species;
        private readonly SwimmerBody _body;
        private readonly IHabitatLayout _layout;
        private readonly ISurface _surface;
        private readonly SensorReading[] _readings = new SensorReading[5];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly int[] _prI, _prII, _prIII, _antenna, _papilla, _anteriorTouch, _tailTouch, _coronet, _left, _right, _motorGanglion;
        private SensoryFilter _prIFilter, _prIIFilter;
        private float _touchFront, _touchTail;
        private float _phase;
        private float _roll;
        private float _swim;
        private float _lean;

        public CionaModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, ISurface surface, SpeciesDefinition species, Vector3 position, int seed)
        {
            _network = network;
            _probe = probe;
            _species = species;
            _layout = layout;
            _surface = surface;
            // Placement only: which way the larva happens to point when it is released.
            var placement = new Random(seed);
            _body = new SwimmerBody(position, Quaternion.Euler((float)placement.NextDouble() * 60f - 30f, (float)placement.NextDouble() * 360f, 0f), BodyRadius, BodyReach);
            var c = network.Connectome;
            _prI = CellGroups.OrEmpty(c, "photo.PR-I");
            _prII = CellGroups.OrEmpty(c, "photo.PR-II");
            _prIII = CellGroups.OrEmpty(c, "photo.PR-III");
            _antenna = CellGroups.OrEmpty(c, "gravity.antenna");
            _papilla = CellGroups.OrEmpty(c, "touch.papilla");
            _anteriorTouch = CellGroups.OrEmpty(c, "touch.anterior");
            _tailTouch = CellGroups.OrEmpty(c, "touch.tail");
            _coronet = CellGroups.OrEmpty(c, "coronet");
            _left = CellGroups.OrEmpty(c, "motor.left");
            _right = CellGroups.OrEmpty(c, "motor.right");
            var mg = new List<int>(_left);
            mg.AddRange(_right);
            mg.AddRange(CellGroups.OrEmpty(c, "cpg.MGIN"));
            _motorGanglion = mg.ToArray();
            _channels.Add(new NeuralChannel("PR-I photoreceptors", "directional ocellus", NeuralChannelKind.Sensory, _prI));
            _channels.Add(new NeuralChannel("PR-II photoreceptors", "dimming", NeuralChannelKind.Sensory, _prII));
            _channels.Add(new NeuralChannel("Antenna cells", "otolith, gravity", NeuralChannelKind.Sensory, _antenna));
            _channels.Add(new NeuralChannel("Motor ganglion", "MGIN, MN", NeuralChannelKind.Central, _motorGanglion));
            _channels.Add(new NeuralChannel("Motor neurons left", "MN1-5 L", NeuralChannelKind.Motor, _left));
            _channels.Add(new NeuralChannel("Motor neurons right", "MN1-5 R", NeuralChannelKind.Motor, _right));
        }

        public Vector3 Position => _body.Position;

        public Quaternion Rotation => _body.Rotation;

        public float Beat => _swim * TailSwing;

        public float BeatPhase => _phase;

        public float Lean => _lean;

        public float Speed => _body.Velocity.magnitude;

        public string Behaviour { get; private set; } = "Resting";

        public string Stage => string.Empty;

        public string Condition => string.Empty;

        public Bounds Bounds => new Bounds(_body.Position, Vector3.one * 1.4f);

        public float WingbeatFrequency => 0f;

        public float Footfall => _swim * 0.4f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(_body.Position, Quaternion.Normalize(_body.Rotation), Vector3.one);

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            var env = _probe.Sample(_body.Position);
            var toLight = Quaternion.Inverse(_body.Rotation) * env.Light.Direction;
            var opsin = env.Light.Weighted(0.3f, 1f, 0.45f, 0.05f);
            var cup = new Vector3(0.7f, 0.55f, 0.45f).normalized;
            var directional = opsin * (0.1f + Mathf.Max(0f, Vector3.Dot(toLight, cup)));
            var prI = _prIFilter.LogContrast(directional, 0.05f, 3f, dt);
            var prII = _prIIFilter.LogContrast(opsin, 0.05f, 3f, dt);
            var gain = _species.SensoryGain;
            CellGroups.Drive(_network, _prI, gain * Mathf.Clamp(12f - 40f * prI, 0f, 150f));
            CellGroups.Drive(_network, _prII, gain * Mathf.Clamp(12f - 60f * prII, 0f, 150f));
            CellGroups.Drive(_network, _prIII, gain * Mathf.Clamp(8f - 25f * prII, 0f, 100f));

            var gravity = Quaternion.Inverse(_body.Rotation) * Vector3.down;
            if (_antenna.Length > 0) _network.SetDrive(_antenna[0], gain * (4f + 70f * Mathf.Max(0f, Vector3.Dot(gravity, new Vector3(0.7f, -0.7f, 0f)))));
            if (_antenna.Length > 1) _network.SetDrive(_antenna[1], gain * (4f + 70f * Mathf.Max(0f, Vector3.Dot(gravity, new Vector3(-0.7f, -0.7f, 0f)))));

            var vibration = Mathf.Clamp01(env.Vibration / 3f);
            CellGroups.Drive(_network, _papilla, gain * (90f * _touchFront + 40f * vibration));
            CellGroups.Drive(_network, _anteriorTouch, gain * (120f * _touchFront + 60f * vibration));
            CellGroups.Drive(_network, _tailTouch, gain * (120f * _touchTail + 60f * vibration));
            CellGroups.Drive(_network, _coronet, gain * 20f * vibration);
            _touchFront *= Mathf.Exp(-dt / 0.3f);
            _touchTail *= Mathf.Exp(-dt / 0.3f);

            _readings[0] = new SensorReading("Light (ocellus)", opsin, "W/m²", Mathf.Clamp01(opsin / 100f));
            _readings[1] = new SensorReading("Tilt", Vector3.Angle(gravity, Vector3.down), "°", Vector3.Angle(gravity, Vector3.down) / 180f);
            _readings[2] = new SensorReading("Vibration", env.Vibration, "mm/s", vibration);
            _readings[3] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(5f, 30f, env.Temperature));
            _readings[4] = new SensorReading("Salinity", env.Salinity, "PSU", env.Salinity / 40f);
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            var left = CellGroups.MeanOutput(_network, _left);
            var right = CellGroups.MeanOutput(_network, _right);
            var drive = Mathf.Clamp01((left + right) * 0.5f / 25f);
            _swim = Mathf.MoveTowards(_swim, drive > 0.15f ? Mathf.Lerp(0.4f, 1f, drive) : 0f, dt * 2.5f);
            _phase = Mathf.Repeat(_phase + 2f * Mathf.PI * TailBeatHz * dt * (_swim > 0f ? 1f : 0f), 2f * Mathf.PI);
            _roll = Mathf.Repeat(_roll + dt * (_swim > 0f ? 1f : 0f), 1000f);
            var bias = Mathf.Clamp((left - right) / 40f, -0.5f, 0.5f);
            // Stronger firing on one side holds the tail bent to that side; a flick of it turns the resting larva.
            _lean = Mathf.Lerp(_lean, -bias * 1.6f, 1f - Mathf.Exp(-dt / 0.06f));

            var thrust = SwimSpeed * _swim;
            var yaw = bias * 3f + _swim * 0.6f * Mathf.Sin(_roll * 2f * Mathf.PI * TailBeatHz * 0.07f);
            var roll = _swim * 6f;
            if (_body.Step(_layout, _surface, dt, thrust, yaw, 0f, roll, _swim > 0.05f ? 0f : 0.15f, 0.05f, out var contact) && _swim > 0.05f)
            {
                // Running into something presses on whichever end met it: papillae and trunk in front, the tail behind.
                Touch(contact.Point, 0.6f);
            }

            Behaviour = _swim > 0.05f ? (Mathf.Abs(bias) > 0.2f ? "Swimming, turning" : "Swimming bout") : "Resting, sinking slowly";
        }

        public void Touch(Vector3 point, float force)
        {
            var local = Quaternion.Inverse(_body.Rotation) * (point - _body.Position);
            if (local.z > 0f) _touchFront = Mathf.Max(_touchFront, force);
            else _touchTail = Mathf.Max(_touchTail, force);
        }

        public float Girth => BodyRadius;

        // Trunk, and the tail behind it.
        public int Outline(Vector3[] points)
        {
            var back = _body.Rotation * Vector3.back;
            points[0] = _body.Position;
            points[1] = _body.Position + back * 0.4f;
            points[2] = _body.Position + back * 0.8f;
            return 3;
        }

        public void GiveWay(Vector3 offset)
        {
        }

        public int Axis(Vector4[] nodes) => 0;

        public Vector3 AxisFrame => Vector3.zero;

        public void Dispose()
        {
        }
    }
}
