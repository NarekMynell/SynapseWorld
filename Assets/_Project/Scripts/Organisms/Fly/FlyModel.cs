using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;
using Random = System.Random;

namespace SynapseWorld.Organisms.Fly
{
    // Adult Drosophila melanogaster. The whole FlyWire brain runs as a spiking network; sensory organs write Poisson
    // rates into the identified sensory neurons, and the body reads the descending neurons that leave the brain for the
    // ventral nerve cord. The nerve cord itself is not part of the brain connectome, so its motor programs are modelled
    // after NeuroMechFly v2 (Wang-Chen et al. 2024): a tripod-gait generator steered by left/right descending drive,
    // backward walking by MDN (Bidaye et al. 2014), steering by DNa01/DNa02 (Rayshubskiy et al. 2020), escape take-off by
    // the giant fibre DNp01, antennal grooming by aDN (Hampel et al. 2015), proboscis extension by MN9 (Shiu et al. 2024).
    // Spontaneous walking bouts, which arise in the nerve cord and from neuromodulation, are a stochastic process whose
    // rates the descending drive biases.
    internal sealed partial class FlyModel : IOrganismModel, IFlyPose
    {
        private const float StandHeight = 0.55f;
        private const float WalkSpeedMax = 18f;
        private const float TurnRateMax = 4.5f;
        private const float FlightSpeed = 120f;
        private const float WingbeatHz = 218f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly SpeciesDefinition _species;
        private readonly Random _random;
        private readonly int _surfaceMask;
        private readonly SensorReading[] _readings = new SensorReading[8];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly Vector3[] _feet = new Vector3[6];
        private readonly bool[] _swing = new bool[6];
        private readonly Vector3[] _swingFrom = new Vector3[6];
        private readonly float[] _groundTaste = new float[4];

        private Vector3 _position;
        private Quaternion _rotation;
        private Vector3 _velocity;
        private FlyState _state = FlyState.Standing;
        private float _stateTime;
        private float _gaitPhase;
        private float _arousal;
        private float _walkDrive;
        private float _turn;
        private float _flightTime;
        private float _bristleTouch;
        private float _speed;

        public FlyModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, SpeciesDefinition species,
            Vector3 position, int seed)
        {
            _network = network;
            _probe = probe;
            _layout = layout;
            _items = items;
            _species = species;
            _random = new Random(seed);
            _surfaceMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Glass);
            _position = position + Vector3.up * StandHeight;
            _rotation = Quaternion.Euler(0f, (float)_random.NextDouble() * 360f, 0f);
            _arousal = (float)_random.NextDouble();
            SetUpSenses(network.Connectome);
            SetUpMotor(network.Connectome);
            for (var leg = 0; leg < 6; leg++) _feet[leg] = HipWorld(leg) + _rotation * (Vector3.down * StandHeight);
        }

        public Vector3 Position => _position;

        public Quaternion Rotation => _rotation;

        public float Speed => _speed;

        public string Behaviour { get; private set; } = "Standing";

        public Bounds Bounds => new Bounds(_position, Vector3.one * 3.2f);

        public float WingbeatFrequency => _state == FlyState.Flying ? WingbeatHz : 0f;

        public float Footfall => _state == FlyState.Walking ? Mathf.Clamp01(_speed / WalkSpeedMax) : 0f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(_position + _rotation * HeadOffset, _rotation, Vector3.one);

        public IReadOnlyList<Vector3> Feet => _feet;

        public bool Flying => _state == FlyState.Flying;

        public float Proboscis { get; private set; }

        public float Grooming => _state == FlyState.Grooming ? 1f : 0f;

        public float Time { get; private set; }

        // Brain sits in the head, about 1.05 mm ahead of the thorax centre.
        private static Vector3 HeadOffset => new Vector3(0f, 0.12f, 1.05f);

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            SenseVision(dt);
            SenseChemistry(dt);
            SenseMechanics(dt);
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            Time += dt;
            ReadDescendingDrive(dt);
            switch (_state)
            {
                case FlyState.Flying:
                    Fly(dt);
                    break;
                default:
                    Walk(dt);
                    break;
            }

            _stateTime += dt;
        }

        public void Touch(Vector3 point, float force)
        {
            _bristleTouch = Mathf.Max(_bristleTouch, force);
        }

        public bool MapToWorld(Vector3[] bodyPoints, Vector3[] worldPoints, int count) => false;

        public void Dispose()
        {
        }

        private Vector3 HipWorld(int leg) => _position + _rotation * FlyAnatomy.Hip(leg);

        private void SetState(FlyState state)
        {
            if (_state == state) return;
            _state = state;
            _stateTime = 0f;
        }
    }
}
