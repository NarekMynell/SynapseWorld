using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Platynereis
{
    // Platynereis dumerilii nectochaete larva. Its whole-body connectome includes the effector cells, so the body reads
    // them directly: prototroch ciliated cells beat unless depolarised (ciliary arrests, Verasztó et al. 2017), chaetal
    // muscles spread the bristles in the hydrodynamic startle (Bezares-Calderón et al. 2018). Rhabdomeric eye
    // photoreceptors depolarise to light; collar receptor neurons sense water vibration. Swimming is helical, with
    // left-right differences in ciliary beating steering the larva.
    internal sealed class PlatynereisModel : IOrganismModel, IPlatynereisPose
    {
        private const float SwimSpeed = 0.9f;
        private const float BodyRadius = 0.09f;
        private const float BodyReach = 0.16f;
        private const float ArrestRate = 18f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly SpeciesDefinition _species;
        private readonly SwimmerBody _body;
        private readonly IHabitatLayout _layout;
        private readonly ISurface _surface;
        private readonly SensorReading[] _readings = new SensorReading[4];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly int[] _adultEye, _eyespot, _collar, _chaetalSense, _prototroch, _ciliaOther, _chaetalMuscle, _ciliomotor;
        private readonly float[] _cellX;
        private float _touch;

        public PlatynereisModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, ISurface surface, SpeciesDefinition species, Vector3 position, int seed)
        {
            _network = network;
            _probe = probe;
            _species = species;
            var random = new System.Random(seed);
            _layout = layout;
            _surface = surface;
            _body = new SwimmerBody(position, Quaternion.Euler(-60f + (float)random.NextDouble() * 30f, (float)random.NextDouble() * 360f, 0f), BodyRadius, BodyReach);
            var c = network.Connectome;
            _adultEye = CellGroups.OrEmpty(c, "photo.adultEye");
            _eyespot = CellGroups.OrEmpty(c, "photo.eyespot");
            _collar = CellGroups.OrEmpty(c, "mechano.collar");
            _chaetalSense = CellGroups.OrEmpty(c, "mechano.chaetal");
            _prototroch = CellGroups.OrEmpty(c, "cilia.prototroch");
            _ciliaOther = CellGroups.OrEmpty(c, "cilia.other");
            _chaetalMuscle = CellGroups.OrEmpty(c, "muscle.chaetal");
            _ciliomotor = CellGroups.OrEmpty(c, "motor.ciliomotor");
            _cellX = c.Cells.X;
            _channels.Add(new NeuralChannel("Eye photoreceptors", "adult eyes and eyespots", NeuralChannelKind.Sensory, Concat(_adultEye, _eyespot)));
            _channels.Add(new NeuralChannel("Collar receptors", "hydrodynamic vibration", NeuralChannelKind.Sensory, _collar));
            _channels.Add(new NeuralChannel("Ciliomotor neurons", "MC, Ser-h1, Loop", NeuralChannelKind.Central, _ciliomotor));
            _channels.Add(new NeuralChannel("Ciliary bands", "prototroch and other ciliated cells", NeuralChannelKind.Motor, Concat(_prototroch, _ciliaOther)));
            _channels.Add(new NeuralChannel("Chaetal muscles", "startle", NeuralChannelKind.Motor, _chaetalMuscle));
        }

        public Vector3 Position => _body.Position;

        public Quaternion Rotation => _body.Rotation;

        public float Ciliation { get; private set; } = 1f;

        public float Chaetae { get; private set; }

        public float Speed => _body.Velocity.magnitude;

        public string Behaviour { get; private set; } = "Swimming";

        public string Stage => string.Empty;

        public string Condition => string.Empty;

        public Bounds Bounds => new Bounds(_body.Position, Vector3.one * 0.5f);

        public float WingbeatFrequency => 0f;

        public float Footfall => Ciliation * 0.25f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(_body.Position, Quaternion.Normalize(_body.Rotation), Vector3.one);

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            var env = _probe.Sample(_body.Position);
            var toLight = Quaternion.Inverse(_body.Rotation) * env.Light.Direction;
            var opsin = env.Light.Weighted(0.6f, 1f, 0.5f, 0.05f);
            var gain = _species.SensoryGain;
            foreach (var cell in _adultEye) _network.SetDrive(cell, gain * Rhabdomeric(opsin, toLight, cell));
            foreach (var cell in _eyespot) _network.SetDrive(cell, gain * Rhabdomeric(opsin, toLight, cell));
            var vibration = Mathf.Clamp01(env.Vibration / 2f);
            _network.SetDrive(_collar, gain * (2f + 160f * vibration + 80f * _touch));
            _network.SetDrive(_chaetalSense, gain * 140f * _touch);
            _touch *= Mathf.Exp(-dt / 0.3f);

            _readings[0] = new SensorReading("Light (eyes)", opsin, "W/m²", Mathf.Clamp01(opsin / 100f));
            _readings[1] = new SensorReading("Vibration", env.Vibration, "mm/s", vibration);
            _readings[2] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(5f, 30f, env.Temperature));
            _readings[3] = new SensorReading("Salinity", env.Salinity, "PSU", env.Salinity / 40f);
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            float left = 0f, right = 0f, beating = 0f;
            foreach (var cell in _prototroch)
            {
                var beat = _network.Output(cell) < ArrestRate ? 1f : 0f;
                beating += beat;
                if (_cellX[cell] < 0f) left += beat;
                else right += beat;
            }

            var count = Mathf.Max(1, _prototroch.Length);
            Ciliation = Mathf.Lerp(Ciliation, beating / count, 1f - Mathf.Exp(-dt / 0.1f));
            Chaetae = Mathf.Lerp(Chaetae, Mathf.Clamp01(CellGroups.MeanOutput(_network, _chaetalMuscle) / 20f), 1f - Mathf.Exp(-dt / 0.06f));
            var asymmetry = (right - left) / count;
            var thrust = SwimSpeed * Ciliation * (1f - Chaetae * 0.8f);
            if (_body.Step(_layout, _surface, dt, thrust, asymmetry * 2.5f, asymmetry * 1.2f, 2.2f * Ciliation, Ciliation < 0.3f ? 0.3f : 0f, 0.02f, out _) && Ciliation > 0.3f)
            {
                _touch = Mathf.Max(_touch, 0.5f);
            }

            Behaviour = Chaetae > 0.4f ? "Startle, chaetae spread" : Ciliation < 0.3f ? "Ciliary arrest, sinking" : Mathf.Abs(asymmetry) > 0.15f ? "Swimming, steering" : "Swimming (helical)";
        }

        public void Touch(Vector3 point, float force) => _touch = Mathf.Max(_touch, force);

        public float Girth => BodyRadius;

        public float Breadth => 0.13f;

        public int Outline(Vector3[] points)
        {
            points[0] = _body.Position;
            return 1;
        }

        public void GiveWay(Vector3 offset)
        {
        }

        public int Axis(Vector4[] nodes) => 0;

        public Vector3 AxisFrame => Vector3.zero;

        public void Dispose()
        {
        }

        // Rhabdomeric photoreceptors depolarise with light; their pigment cups face outward on their own side.
        private float Rhabdomeric(float irradiance, Vector3 toLight, int cell)
        {
            var side = _cellX[cell] < 0f ? -1f : 1f;
            var axis = new Vector3(0.75f * side, 0.45f, 0.5f).normalized;
            var effective = irradiance * (0.15f + Mathf.Max(0f, Vector3.Dot(toLight, axis)));
            return 3f + 120f * effective / (effective + 25f);
        }

        private static int[] Concat(params int[][] groups)
        {
            var list = new List<int>();
            foreach (var g in groups) list.AddRange(g);
            return list.ToArray();
        }
    }
}
