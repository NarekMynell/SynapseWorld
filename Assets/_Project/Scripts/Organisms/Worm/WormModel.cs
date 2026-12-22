using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Caenorhabditis elegans on a moist substrate.
    // Nervous system: the full graded connectome with channel noise. Sensory transduction writes currents into the
    // identified sensory neurons, the stretch receptors of the motor circuit among them. Nothing here chooses a
    // behaviour: the command neurons settle the direction (WormCommand), and the command that leads lets its own motor
    // neurons answer the stretch of the body (AVB the B type, Xu et al. 2018; AVA the A type, Gao et al. 2018).
    // Body: joints bent by the 95 body-wall muscle cells of the connectome, row by row, in a medium that resists
    // sideways motion (WormBody). The undulation is not prescribed: it comes of the stretch receptors of the motor
    // neurons, the muscles and the load on the body together (WormMotor).
    // What the two sexes do not share is in HermaphroditeModel and MaleModel.
    internal abstract partial class WormModel : IOrganismModel, IWormPose, IWormMechanic, IAged
    {
        private const int Last = WormAnatomy.Segments;
        private const int NodeCount = WormAnatomy.Nodes;
        // The reconstruction reaches out to this far across the body; cells are fitted inside the simulated body.
        private const float FrameReach = 0.08f;
        private const float InsideBody = 0.82f;
        // Receptor current of a fully stimulated mechanoreceptor or nociceptor: enough to depolarise the cell by about
        // 30 mV in this network, the size of a saturating receptor potential.
        private const float ReceptorCurrent = 40f;
        // Current of the dopaminergic neurons that feel the texture of a bacterial lawn, on a full lawn.
        private const float LawnTextureCurrent = 6f;
        // A gentle touch already saturates the touch receptors; half of the full answer at this share of the tool's force.
        private const float GentleHalfForce = 0.1f;
        private const int SharedReadings = 9;
        // Drag across a millimetre of body on wet ground is the unit of force here (WormContact); in water it is a
        // hundredth of that, and nearly as much along the body as across.
        private const float GroundDrag = 1f;
        private const float GroundRatio = 40f;
        private const float WaterDrag = 0.01f;
        private const float WaterRatio = 1.5f;
        private const float SpeedSeconds = 0.3f;
        // How much of its tempo the motor circuit loses to the dopamine of the neurons that feel a lawn (basal slowing: a
        // well-fed worm bends about a third less often on food; Sawin, Ranganathan & Horvitz 2000).
        private const float LawnSlowing = 0.35f;
        // The same on any ground, against the rhythm in water: touch receptors hold the rhythm back (Korta et al. 2007).
        // Set so that adults bend as often as the animals do, off food (Sawin et al. 2000) and on it (Mowrey et al. 2014).
        private const float GroundSlowing = 0.35f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IPheromoneRelease _pheromones;
        private readonly IHabitatItems _items;
        private readonly SpeciesDefinition _species;
        private readonly IWormFrame _frame;
        private readonly IWormPosture _posture;
        private readonly IWormMotion _motion;
        private readonly IWormMotor _motor;
        private readonly IWormGround _ground;
        private readonly Vector3[] _nodes;
        private readonly float[] _radii;
        private readonly IWormCommand _command;
        private readonly ILarvalLife _youth;
        private readonly List<SensorReading> _readings = new List<SensorReading>();
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly WormNeurons _cells;
        private float _dopamine;
        private float _lawnFelt;
        private float _tempo = 1f;
        private float _speed;
        private float _bacteria;
        private float _wetness;
        // How far the body is under water, 0..1.
        private float _swim;
        private Vector3 _middle;

        protected WormModel(WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
        {
            _network = network;
            _probe = habitat.Probe;
            _pheromones = habitat.Pheromones;
            _items = habitat.Items;
            _species = species;
            _frame = flesh.Frame;
            _posture = flesh.Posture;
            _motion = flesh.Motion;
            _motor = flesh.Motor;
            _ground = flesh.Ground;
            _command = flesh.Command;
            _youth = flesh.Youth;
            Belly = flesh.Belly;
            _nodes = _frame.Nodes;
            _radii = _frame.Radii;
            for (var i = 0; i < SharedReadings; i++) _readings.Add(default);

            _cells = new WormNeurons(network.Connectome);
            _channels.Add(new NeuralChannel("Touch receptors", "ALM, AVM, PLM, PVM", NeuralChannelKind.Sensory, Concat(_cells.TouchAnterior, _cells.TouchPosterior)));
            _channels.Add(new NeuralChannel("Chemosensory", "ASE, AWA, AWC, ASK", NeuralChannelKind.Sensory, Concat(_cells.SaltOn, _cells.SaltOff, _cells.Awa, _cells.Awc, _cells.Ask)));
            _channels.Add(new NeuralChannel("Nociceptors", "ASH, ADL", NeuralChannelKind.Sensory, Concat(_cells.Ash, _cells.Adl)));
            _channels.Add(new NeuralChannel("Thermosensory", "AFD", NeuralChannelKind.Sensory, _cells.Afd));
            _channels.Add(new NeuralChannel("Forward command", "AVB, PVC", NeuralChannelKind.Central, _cells.Forward));
            _channels.Add(new NeuralChannel("Reversal command", "AVA, AVD, AVE", NeuralChannelKind.Central, _cells.Reverse));
            _channels.Add(new NeuralChannel("Head motor", "SMD, RMD", NeuralChannelKind.Motor, Concat(_cells.HeadDorsal, _cells.HeadVentral, _cells.NeckDorsal, _cells.NeckVentral)));
            _channels.Add(new NeuralChannel("B motor neurons", "DB, VB, forward", NeuralChannelKind.Motor, Concat(_cells.DorsalB, _cells.VentralB)));
            _channels.Add(new NeuralChannel("A motor neurons", "DA, VA, backward", NeuralChannelKind.Motor, Concat(_cells.DorsalA, _cells.VentralA)));
            _channels.Add(new NeuralChannel("Body-wall muscles", "95 cells in four quadrants", NeuralChannelKind.Motor, Concat(_cells.MuscleDorsal, _cells.MuscleVentral)));
            _channels.Add(new NeuralChannel("Dopamine neurons", "CEP, ADE, PDE", NeuralChannelKind.Central, _cells.FoodMechano));

            Settle(0f);
        }

        public abstract float CuticleCue { get; }

        public float Belly { get; }

        public virtual bool Clings(int node) => false;

        public IWormFrame Frame => _frame;

        public string Stage => _youth.Stage;

        public virtual string Condition => string.Empty;

        // Whether a day let pass changes anything for this animal now.
        public bool Ages => !IsAdult || AgesAsAdult;

        // Whether the last moult is behind it. A larva senses and crawls as the adult does, on the adult's nervous system;
        // it does not mate.
        protected bool IsAdult => _youth.IsAdult;

        // What a larva is, for whoever looks at it.
        protected string LarvalState => $"{_frame.Length * 1000f:0} µm long{(OnFood ? string.Empty : ", not growing off food")}";

        protected virtual bool AgesAsAdult => false;

        // The last moult is done.
        protected virtual void ComeOfAge()
        {
        }

        // The adult's life a number of days on.
        protected virtual void AgeAdult(float days)
        {
        }

        // Reversal drive from cells the other sex does not have.
        protected virtual float ExtraReversal => 0f;

        // Steady current in the B-type neurons while the wave runs forward, pA. Through their gap junctions with AVB it
        // holds the forward command up.
        protected abstract float ForwardHoldCurrent { get; }

        // How fast the motor circuit of this sex runs, against the hermaphrodite's.
        protected abstract float Pace { get; }

        // How much of the crawling is held back, 0..1.
        protected virtual float Stillness => 0f;

        // Ascarosides given off, attomoles a second, spread over the body.
        protected virtual float AscarosideRelease => 0f;

        // How strongly ASK and ADL answer ascarosides, against the male's ASK and the hermaphrodite's ADL.
        protected abstract float AskShare { get; }

        protected abstract float AdlShare { get; }

        // Ascarosides in the water of the ground at the nose, nM.
        protected float Ascaroside { get; private set; }

        protected IWormPosture Posture => _posture;

        protected INeuralNetwork Network => _network;

        protected IEnvironmentProbe Probe => _probe;

        protected float SensoryGain => _species.SensoryGain;

        // Muscle tempo against that at 20 C.
        protected float Tempo => _tempo;

        protected bool OnFood => _bacteria > 0.1f;

        protected virtual void SenseMore(float dt)
        {
        }

        protected virtual void ActMore(float dt)
        {
        }

        // Bends that muscles of this sex alone add to what the body-wall muscles ask of the joints.
        protected virtual void BendMore(float[] rest)
        {
        }

        protected virtual void CoupleMore(float dt)
        {
        }

        protected virtual string Describe(string behaviour) => behaviour;

        // What the motor circuit is asked for now: the direction of the leading command, how strongly it lets its motor
        // neurons answer (less where his tail holds a male still), how fast it runs, the current that holds the forward
        // command up, how much of a turn is to follow a reversal, and how far the head swings.
        private MotorOrder Order =>
            new MotorOrder(_command.Forwards, Mathf.Lerp(0.5f, 1.2f, _command.Drive) * (1f - Stillness), Rhythm, ForwardHoldCurrent, _command.Turn, _command.Steer);

        // By sex and temperature, slower on the ground than in water and slower still on food.
        private float Rhythm => Pace * _tempo * (1f - GroundSlowing * (1f - _swim)) * (1f - LawnSlowing * _dopamine);

        protected void AddChannel(NeuralChannel channel) => _channels.Add(channel);

        protected void AddReading(SensorReading reading) => _readings.Add(reading);

        public Vector3 Position => _frame.Centre;

        public Quaternion Rotation => Quaternion.LookRotation(_posture.Heading, Vector3.up);

        public float Speed => _speed;

        public string Behaviour { get; private set; } = "Crawling forward";

        public Bounds Bounds
        {
            get
            {
                var b = new Bounds(_nodes[0], Vector3.one * 0.2f);
                for (var i = 1; i < NodeCount; i++) b.Encapsulate(_nodes[i]);
                b.Expand(0.15f);
                return b;
            }
        }

        public float WingbeatFrequency => 0f;

        public float Footfall => Mathf.Clamp01(_speed / 0.4f) * 0.3f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(Position, Rotation, Vector3.one);

        public IReadOnlyList<Vector3> Nodes => _nodes;

        public IReadOnlyList<float> Radii => _radii;

        public float PharynxActivity { get; private set; }

        public virtual int Eggs => 0;

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            Grow(dt * _tempo / 3600f);
            ActMore(dt);
            _command.Decide(dt, ExtraReversal);
            FeelLawn(dt);
            Behaviour = Describe(Doing());
            _motor.Contract(dt, Order);
            BendMore(_posture.Rest);
            Feed(dt);
            Excrete(dt);
        }

        // Its life a number of days on. A larva grows by them where it feeds, and what is left of them once it is adult
        // goes to the adult.
        public void Age(float days)
        {
            var hours = days * 24f;
            var larva = !IsAdult;
            if (larva && !OnFood) return;
            if (IsGrowing)
            {
                var left = _youth.Pass(hours);
                _middle = Middle();
                if (larva)
                {
                    if (!IsAdult) return;
                    ComeOfAge();
                    hours = left;
                }
            }

            if (hours > 0f) AgeAdult(hours / 24f);
        }

        // It grows only where it feeds: a larva that hatches away from food stays as it hatched (Baugh 2013).
        private bool IsGrowing => !_youth.IsGrown && OnFood;

        private void Grow(float hours)
        {
            if (!IsGrowing) return;
            var larva = !IsAdult;
            _youth.Grow(hours);
            if (larva && IsAdult) ComeOfAge();
        }

        public void Brace(float dt)
        {
            _motion.ClearLoads();
            _swim = Mathf.Max(_ground.Submerged, Mathf.Clamp01((_wetness - 0.9f) * 10f));
            _posture.SetMedium(Mathf.Lerp(GroundDrag, WaterDrag, _swim), Mathf.Lerp(GroundRatio, WaterRatio, _swim));
            _ground.Brace(this);
        }

        public void Couple(float dt) => CoupleMore(dt);

        public void Move(float dt) => _motion.Step(dt);

        public void Ground(float seconds) => _ground.Survey(seconds, _command.Forwards);

        public void Settle(float seconds)
        {
            _motion.Settle(seconds);
            var middle = Middle();
            if (seconds > 0f) _speed = Mathf.Lerp(_speed, Vector3.Distance(_middle, middle) / seconds, 1f - Mathf.Exp(-seconds / SpeedSeconds));
            _middle = middle;
        }

        private Vector3 Middle()
        {
            var middle = Vector3.zero;
            for (var i = 0; i < NodeCount; i++) middle += _nodes[i];
            return middle / NodeCount;
        }

        public float Girth => WormAnatomy.BodyRadius;

        public int Outline(Vector3[] points)
        {
            var count = Mathf.Min(points.Length, 13);
            for (var i = 0; i < count; i++) points[i] = _nodes[Mathf.Min(Last, i * Last / (count - 1))];
            return count;
        }

        // Worms settle what they touch in their own mechanics (WormMechanics).
        public void GiveWay(Vector3 offset)
        {
        }

        public bool MapToWorld(Vector3[] bodyPoints, Vector3[] worldPoints, int count)
        {
            var frame = _network.Connectome.Metadata.Frame;
            if (frame == null) return false;
            var head = frame.HeadZ;
            var span = frame.TailZ - head;
            for (var p = 0; p < count; p++)
            {
                var b = bodyPoints[p];
                var s = Mathf.Clamp01((b.z - head) / span) * Last;
                var i = Mathf.Min((int)s, Last - 1);
                var f = s - i;
                var centre = Vector3.Lerp(_nodes[i], _nodes[i + 1], f);
                var tangent = (_nodes[i] - _nodes[i + 1]).normalized;
                var right = Vector3.Cross(Vector3.up, tangent);
                right = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
                // Worms crawl on their side: the dorsoventral axis lies in the substrate plane. Across the body the
                // positions are scaled to the local radius, so no cell or fibre leaves the cuticle.
                var fit = InsideBody * Mathf.Lerp(_radii[i], _radii[i + 1], f) / FrameReach;
                worldPoints[p] = centre + right * (b.y * fit) + Vector3.up * (b.x * fit);
            }

            return true;
        }

        public void Dispose()
        {
        }

        // Dopamine from the neurons that feel the bacterial lawn slows the motor circuit (basal slowing response). Their
        // activity is taken over 1.5 s before it counts, so that what their noise adds and takes away cancels.
        private void FeelLawn(float dt)
        {
            _lawnFelt = Mathf.Lerp(_lawnFelt, CellGroups.MeanActivity(_network, _cells.FoodMechano), 1f - Mathf.Exp(-dt / 1.5f));
            _dopamine = Mathf.Clamp01(_lawnFelt * 3f);
            PharynxActivity = Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.Pharynx) * 10f + _bacteria);
        }

        private string Doing()
        {
            if (_ground.Submerged > 0.5f) return _command.Forwards ? "Swimming" : "Swimming backward";
            if (!_command.Forwards) return "Reversing";
            if (_motor.IsTurning) return "Turning sharply";
            if (_dopamine > 0.35f) return OnFood ? "Slow, on food" : "Slowed";
            return _command.Drive > 0.6f ? "Crawling fast" : "Crawling forward";
        }

        private void Feed(float dt)
        {
            if (_bacteria < 0.1f) return;
            if (_items.TryFind(_nodes[0], 0.5f, out var item) && item.Substance.Bacteria > 0f) item.Consume(dt * 0.00002f * PharynxActivity);
        }

        // Ascarosides leave the body into the water of the ground under it, a share at every node.
        private void Excrete(float dt)
        {
            var each = AscarosideRelease * dt / NodeCount;
            if (each <= 0f || _wetness <= 0f) return;
            for (var i = 0; i < NodeCount; i++) _pheromones.Release(_nodes[i], each);
        }

        private static int[] Concat(params int[][] groups)
        {
            var list = new List<int>();
            foreach (var g in groups) list.AddRange(g);
            return list.ToArray();
        }
    }
}
