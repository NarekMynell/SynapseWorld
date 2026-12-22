using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Adult Drosophila melanogaster. The whole FlyWire brain runs as a spiking network; sensory organs write Poisson
    // rates into the identified sensory neurons, and the body reads the descending neurons that leave the brain for the
    // ventral nerve cord. Nothing here chooses a behaviour: every movement is a fixed function of descending or motor
    // neuron firing, and what looks spontaneous comes from the brain's own background activity.
    // The nerve cord is not part of the brain connectome, so its motor programs are stand-ins with fixed gains:
    // a tripod-gait generator (after NeuroMechFly v2, Wang-Chen et al. 2024) whose speed follows the forward-walking
    // descending neurons and whose turning follows the left-right difference of the steering neurons DNa02 and DNa01
    // (Rayshubskiy et al. 2024), backward walking by MDN (Bidaye et al. 2014), escape take-off by the giant fibre
    // DNp01, antennal grooming by aDN (Hampel et al. 2015) and proboscis extension by MN9 (Shiu et al. 2024).
    //
    // One internal state is modelled. Arousal is not in a wiring diagram: amines set how excitable the whole brain
    // is. Here it rises with daylight (flies are day-active) and with hunger (starved flies are restless, Lee & Park
    // 2004; Yu et al. 2016), falls after a meal, and is expressed as the level of background synaptic activity. A
    // well-fed fly in the dark falls still because its brain does.
    internal sealed partial class FlyModel : IOrganismModel, IFlyPose
    {
        private const float WingbeatHz = 218f;
        private const float QuietBackground = 0.6f;
        private const float HungerSeconds = 900f;
        private const float MealSeconds = 45f;
        private const float Daylight = 40f;
        private const float ArousalSeconds = 8f;
        private const float SwingSeconds = 0.07f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly ISurface _surface;
        private readonly IFlyFeet _feet;
        private readonly SpeciesDefinition _species;
        private readonly SensorReading[] _readings = new SensorReading[10];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();

        private Vector3 _position;
        private Quaternion _rotation;
        private Vector3 _velocity;
        // Stepping from the ground onto a stem, the feet find the new surface at once but the body swings over to it: what
        // is left of that swing, as an offset and a turn from where the body is heading.
        private Vector3 _lagging;
        private Quaternion _turning = Quaternion.identity;
        private FlyState _state = FlyState.Standing;
        private float _speed;
        private float _hunger = 0.6f;
        private float _arousal;

        public FlyModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, ISurface surface, IFlyFeet feet,
            SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
        {
            _network = network;
            _probe = probe;
            _layout = layout;
            _items = items;
            _surface = surface;
            _feet = feet;
            _species = species;
            // Placement only: which way the animal happens to face when it is set down.
            _rotation = heading.HasValue ? Quaternion.LookRotation(heading.Value, Vector3.up) : Quaternion.Euler(0f, (float)(new System.Random(seed).NextDouble() * 360.0), 0f);
            _position = position + Vector3.up * FlyAnatomy.StandHeight;
            SetUpSenses(network.Connectome);
            SetUpMotor(network.Connectome);
            Settle();
        }

        public Vector3 Position => _position + _lagging;

        public Quaternion Rotation => Quaternion.Normalize(_turning * _rotation * Quaternion.Euler(_bow, 0f, 0f));

        public float Speed => _speed;

        public string Behaviour { get; private set; } = "Standing";

        public string Stage => string.Empty;

        public string Condition => string.Empty;

        public Bounds Bounds => new Bounds(_position, Vector3.one * 3.6f);

        public float WingbeatFrequency => _state == FlyState.Flying && !_falling ? WingbeatHz : 0f;

        public float Footfall => _state == FlyState.Walking ? Mathf.Clamp01(_speed / WalkSpeedMax) : 0f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(Position + Rotation * FlyAnatomy.BrainOffset, Rotation, Vector3.one);

        public IReadOnlyList<Vector3> Feet => _feet.Places;

        public bool Flying => _state == FlyState.Flying && !_falling;

        public float Proboscis { get; private set; }

        public float Grooming { get; private set; }

        public float Time { get; private set; }

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            SenseVision(dt);
            SenseChemistry(dt);
            SenseMechanics(dt);
            UpdateArousal(dt);
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            Time += dt;
            ReadDescendingDrive(dt);
            var was = _position;
            var faced = _rotation;
            var walking = _state != FlyState.Flying;
            if (walking) Walk(dt);
            else Fly(dt);
            SwingOver(was, faced, walking, dt);
        }

        public void Touch(Vector3 point, float force) => _bristleTouch = Mathf.Max(_bristleTouch, force);

        private void SwingOver(Vector3 was, Quaternion faced, bool walking, float dt)
        {
            var keep = Mathf.Exp(-dt / SwingSeconds);
            _lagging *= keep;
            _turning = Quaternion.Slerp(Quaternion.identity, _turning, keep);
            if (!walking) return;
            var jump = was - _position;
            if (jump.magnitude > Mathf.Max(0.12f, Mathf.Abs(_walkSpeed) * dt * 3f)) _lagging = Vector3.ClampMagnitude(_lagging + jump, 2.5f);
            if (Quaternion.Angle(faced, _rotation) > Mathf.Max(6f, Mathf.Abs(_turn) * dt * 2f)) _turning = _turning * faced * Quaternion.Inverse(_rotation);
        }

        private void UpdateArousal(float dt)
        {
            _hunger = Mathf.Clamp01(_hunger + dt / HungerSeconds);
            var daylight = Mathf.Clamp01(_probe.Light(_position).Total / Daylight);
            // Arousal follows its drive over several seconds; a fly just set down starts calm.
            var drive = Mathf.Clamp01(0.55f * _hunger + 0.55f * daylight);
            _arousal += (drive - _arousal) * (1f - Mathf.Exp(-dt / ArousalSeconds));
            _network.SetBackgroundLevel(Mathf.Lerp(QuietBackground, 1f, _arousal));
            _readings[9] = new SensorReading("Arousal (hunger, daylight)", _arousal * 100f, "%", _arousal);
        }

        public float Girth => FlyAnatomy.BodyGirth;

        public float Breadth => 1.2f;

        // Head and thorax, and the abdomen behind them.
        public int Outline(Vector3[] points)
        {
            var forward = _rotation * Vector3.forward;
            points[0] = _position + forward * 0.55f;
            points[1] = _position - forward * 0.55f;
            return 2;
        }

        // A walking fly steps aside along the surface it stands on; in the air there is room enough.
        public void GiveWay(Vector3 offset)
        {
            if (_state == FlyState.Flying) return;
            _position += Vector3.ProjectOnPlane(offset, _rotation * Vector3.up);
        }

        public int Axis(Vector4[] nodes) => 0;

        public Vector3 AxisFrame => Vector3.zero;

        public void Dispose()
        {
        }
    }
}
