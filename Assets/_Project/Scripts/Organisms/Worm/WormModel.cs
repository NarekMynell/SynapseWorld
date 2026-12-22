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
    // behaviour: direction is the balance of the command interneurons (AVB, PVC against AVA, AVD, AVE) and of the first
    // interneurons of the amphid senses (AIA, AIY against AIB), which noise tips over now and then as in the animal
    // (Roberts et al. 2016), and the command that leads lets its own motor neurons answer the stretch of the body (AVB
    // the B type, Xu et al. 2018; AVA the A type, Gao et al. 2018).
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
        // How much a larva has to grow, hours, before its body is made the size it has reached.
        private const float SizeEveryHours = 0.01f;
        // Command balance (forward minus reversal activity) at which a reversal ends when it has just begun; it begins at
        // zero. The margin stands in for the plateau that keeps the backward command neurons active for a second or two,
        // and it fades by so much a second, so that reversals come in all lengths and none goes on for ever. Below the
        // least the forward command does not lead, however long the worm has backed.
        private const float ForwardAgain = 0.02f;
        private const float AgainFade = 0.004f;
        private const float ForwardLeast = 0.004f;
        // The first interneurons of the amphid senses set how often a worm reverses: AIB brings reversals on, AIY and AIA
        // hold them down (Gray et al. 2005; Larsch et al. 2015). Through the cells between, what they do never reaches the
        // command neurons of this network (a saturated AWC moves the command balance by 0.001), so their activity leans
        // on the balance directly. The most they lean on it either way is about as far as hers wavers by itself: a smell
        // that rises or falls makes reversals rarer or more frequent, as worms prolong their runs up a gradient and turn
        // more often down it (Pierce-Shimomura et al. 1999). Of a lean toward running only so much holds a reversal back:
        // with more, one touch in four of a worm that crawls on bacteria went unanswered.
        private const float SearchMost = 0.01f;
        private const float HoldBackMost = 0.005f;
        // Over how long their activity is taken, s: what the senses do to these cells lasts seconds, their noise a tenth of
        // one. How long after a reversal their lean toward the next one is back in full, s.
        private const float SearchSeconds = 1f;
        private const float SettleSeconds = 2f;
        // The deep turn that follows a reversal is theirs to bring on or to hold down as well (Gray et al. 2005): how much
        // of it there is by itself, and how much the most they lean adds or takes away.
        private const float TurnUsual = 0.8f;
        private const float TurnLean = 0.7f;
        // AIY has a hand in the gradual turns too (Kocabas et al. 2012). Here they come of how far the head swings: shallower
        // while these cells lean on running more than they lately have, deeper while they lean on it less, by this share at
        // the most; what they lately have is taken over so many seconds.
        private const float SwingLean = 0.45f;
        private const float LatelySeconds = 20f;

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
        private readonly IWormGrowth _growth;
        private readonly float _girdle;
        private readonly List<SensorReading> _readings = new List<SensorReading>();
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly WormNeurons _cells;
        private float _direction = 1f;
        private float _larvalHours;
        // What it has grown by since its body was last made the size it has reached: the steps are too short to be added
        // to all its hours one by one.
        private float _ungrown;
        private float _balance;
        private float _search;
        // How they have leant lately, and what that makes of the swings of the head.
        private float _lately, _steer;
        // For how long the worm has gone the way it goes, s.
        private float _lasted = SettleSeconds;
        private float _turning;
        private float _dopamine;
        private float _lawnFelt;
        private float _tempo = 1f;
        private float _speed;
        private float _drive;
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
            _growth = flesh.Growth;
            _girdle = flesh.Girdle;
            _larvalHours = flesh.LarvalHours;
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

        public string Stage => IsAdult ? string.Empty : $"larva, stage L{WormLife.Stage(_larvalHours)}";

        public virtual string Condition => string.Empty;

        // Whether a day let pass changes anything for this animal now.
        public bool Ages => !IsAdult || AgesAsAdult;

        // Whether the last moult is behind it. A larva senses and crawls as the adult does, on the adult's nervous system;
        // it does not mate.
        protected bool IsAdult => _larvalHours < 0f || _larvalHours >= WormLife.AdultHours;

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

        // AIA + AIY - AIB in a worm that crawls off food with nothing to smell, from which the three are counted, and the
        // weight with which they lean on the command balance.
        protected abstract float SearchRest { get; }

        protected abstract float SearchWeight { get; }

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
        private MotorOrder Order => new MotorOrder(_direction > 0f, Mathf.Lerp(0.5f, 1.2f, _drive) * (1f - Stillness), Rhythm, ForwardHoldCurrent, _turning, _steer);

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
            Decide(dt);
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
                var toAdult = WormLife.AdultHours - _larvalHours;
                _larvalHours = Mathf.Min(_larvalHours + hours, WormLife.FullHours);
                Resize();
                _middle = Middle();
                if (larva)
                {
                    if (!IsAdult) return;
                    ComeOfAge();
                    hours -= toAdult;
                }
            }

            if (hours > 0f) AgeAdult(hours / 24f);
        }

        // It grows only where it feeds: a larva that hatches away from food stays as it hatched (Baugh 2013).
        private bool IsGrowing => _larvalHours >= 0f && _larvalHours < WormLife.FullHours && OnFood;

        private void Grow(float hours)
        {
            if (!IsGrowing) return;
            _ungrown += hours;
            if (_ungrown < SizeEveryHours) return;
            var larva = !IsAdult;
            _larvalHours += _ungrown;
            _ungrown = 0f;
            Resize();
            if (larva && IsAdult) ComeOfAge();
        }

        private void Resize()
        {
            var share = WormLife.Length(_larvalHours);
            _growth.Resize(_species.BodyLength * share, _girdle * WormLife.Girth(share));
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

        public void Ground(float seconds) => _ground.Survey(seconds, _direction > 0f);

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

        private void Decide(float dt)
        {
            var forward = CellGroups.MeanActivity(_network, _cells.Forward);
            var reverse = CellGroups.MeanActivity(_network, _cells.Reverse) + ExtraReversal;
            var search = CellGroups.MeanActivity(_network, _cells.Aia) + CellGroups.MeanActivity(_network, _cells.Aiy) - CellGroups.MeanActivity(_network, _cells.Aib) - SearchRest;
            _search = Mathf.Lerp(_search, search, 1f - Mathf.Exp(-dt / SearchSeconds));
            _balance = Mathf.Lerp(_balance, forward - reverse, 1f - Mathf.Exp(-dt / 0.3f));
            var lean = Mathf.Clamp(SearchWeight * _search, -SearchMost, SearchMost);
            _lately = Mathf.Lerp(_lately, lean, 1f - Mathf.Exp(-dt / LatelySeconds));
            _steer = SwingLean * (lean - _lately) / SearchMost;
            _turning = Mathf.Clamp01(TurnUsual - TurnLean * lean / SearchMost);
            // The cord follows whichever command leads. Coming back needs a margin, because the motor neurons of the
            // running direction hold their own command up through gap junctions.
            _lasted += dt;
            if (_direction > 0f)
            {
                var settled = lean < 0f ? Mathf.Clamp01(_lasted / SettleSeconds) : 1f;
                if (_balance + Mathf.Min(lean, HoldBackMost) * settled < 0f) Head(-1f);
            }
            else if (_balance > ForwardLeast && _balance + lean > ForwardAgain - AgainFade * _lasted) Head(1f);
            _drive = Mathf.Clamp01((_direction > 0f ? forward : reverse) * 4f);

            // Dopamine from the neurons that feel the bacterial lawn slows the motor circuit (basal slowing response).
            // Their activity is taken over 1.5 s before it counts, so that what their noise adds and takes away cancels.
            _lawnFelt = Mathf.Lerp(_lawnFelt, CellGroups.MeanActivity(_network, _cells.FoodMechano), 1f - Mathf.Exp(-dt / 1.5f));
            _dopamine = Mathf.Clamp01(_lawnFelt * 3f);
            PharynxActivity = Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.Pharynx) * 10f + _bacteria);

            Behaviour = _direction < 0f ? "Reversing" : _motor.IsTurning ? "Turning sharply" : _dopamine > 0.35f ? (OnFood ? "Slow, on food" : "Slowed") : _drive > 0.6f ? "Crawling fast" : "Crawling forward";
            if (_ground.Submerged > 0.5f) Behaviour = _direction < 0f ? "Swimming backward" : "Swimming";
            Behaviour = Describe(Behaviour);
        }

        private void Head(float direction)
        {
            _direction = direction;
            _lasted = 0f;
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
