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
    // behaviour: direction is the balance of the command interneurons (AVB, PVC against AVA, AVD, AVE), which noise
    // tips over now and then as in the animal (Roberts et al. 2016), and the command that leads lets its own motor
    // neurons answer the stretch of the body (AVB the B type, Xu et al. 2018; AVA the A type, Gao et al. 2018).
    // Body: joints bent by the 95 body-wall muscle cells of the connectome, row by row, in a medium that resists
    // sideways motion (WormBody). The undulation is not prescribed: it comes of the stretch receptors of the motor
    // neurons, the muscles and the load on the body together (WormMotor).
    // What the two sexes do not share is in HermaphroditeModel and MaleModel.
    internal abstract partial class WormModel : IOrganismModel, IWormPose, IWormMechanic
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

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IPheromoneRelease _pheromones;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly SpeciesDefinition _species;
        private readonly IWormFrame _frame;
        private readonly IWormPosture _posture;
        private readonly IWormMotion _motion;
        private readonly IWormMotor _motor;
        private readonly IWormGround _ground;
        private readonly Vector3[] _nodes;
        private readonly float[] _radii;
        private readonly float _length;
        private readonly List<SensorReading> _readings = new List<SensorReading>();
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly WormNeurons _cells;
        private float _direction = 1f;
        private float _balance;
        private float _dopamine;
        private float _tempo = 1f;
        private float _speed;
        private float _drive;
        private float _bacteria;
        private float _wetness;
        private Vector3 _middle;

        protected WormModel(WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
        {
            _network = network;
            _probe = habitat.Probe;
            _pheromones = habitat.Pheromones;
            _layout = habitat.Layout;
            _items = habitat.Items;
            _species = species;
            _frame = flesh.Frame;
            _posture = flesh.Posture;
            _motion = flesh.Motion;
            _motor = flesh.Motor;
            _ground = flesh.Ground;
            Belly = flesh.Belly;
            _nodes = _frame.Nodes;
            _radii = _frame.Radii;
            _length = _frame.Length;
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

        public virtual string Condition => string.Empty;

        // Reversal drive from cells the other sex does not have.
        protected virtual float ExtraReversal => 0f;

        // Command balance (forward minus reversal activity) at which a reversal ends; it starts at zero. The margin
        // stands in for the plateau that keeps the backward command neurons active for a second or two.
        protected virtual float ForwardAgain => 0.02f;

        // Steady current in the B-type neurons while the wave runs forward, pA. Through their gap junctions with AVB it
        // holds the forward command up, by 0.028 of the command balance per pA.
        protected virtual float ForwardHoldCurrent => 0.45f;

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

        // Bends that muscles of its own add to what the body-wall muscles ask of the joints.
        protected virtual void BendMore(float[] rest)
        {
        }

        protected virtual void CoupleMore(float dt)
        {
        }

        protected virtual string Describe(string behaviour) => behaviour;

        // What the motor circuit is asked for now: the direction of the leading command, how strongly it lets its motor
        // neurons answer (less on food, where dopamine slows the worm, and where his tail holds a male still), the tempo
        // of muscle at this temperature, and the current that holds the forward command up.
        private MotorOrder Order => new MotorOrder(_direction > 0f, Mathf.Lerp(0.5f, 1.2f, _drive) * (1f - 0.65f * _dopamine) * (1f - Stillness), _tempo, ForwardHoldCurrent);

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
            ActMore(dt);
            Decide(dt);
            _motor.Contract(dt, Order);
            BendMore(_posture.Rest);
            Feed(dt);
            Excrete(dt);
        }

        public void Brace(float dt)
        {
            _motion.ClearLoads();
            var swim = _layout.IsSubmerged(_nodes[0]) ? 1f : Mathf.Clamp01((_wetness - 0.9f) * 10f);
            _posture.SetMedium(Mathf.Lerp(GroundDrag, WaterDrag, swim), Mathf.Lerp(GroundRatio, WaterRatio, swim));
            _ground.Brace(this);
        }

        public void Couple(float dt) => CoupleMore(dt);

        public void Move(float dt) => _motion.Step(dt);

        public void Ground(float seconds) => _ground.Survey(seconds, _direction > 0f);

        public void Settle(float seconds)
        {
            _motion.Settle(seconds);
            var middle = Vector3.zero;
            for (var i = 0; i < NodeCount; i++) middle += _nodes[i];
            middle /= NodeCount;
            if (seconds > 0f) _speed = Mathf.Lerp(_speed, Vector3.Distance(_middle, middle) / seconds, 1f - Mathf.Exp(-seconds / SpeedSeconds));
            _middle = middle;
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
            _balance = Mathf.Lerp(_balance, forward - reverse, 1f - Mathf.Exp(-dt / 0.3f));
            // The cord follows whichever command leads. Coming back needs a small margin, because the motor neurons of
            // the running direction hold their own command up through gap junctions.
            if (_direction > 0f && _balance < 0f) _direction = -1f;
            else if (_direction < 0f && _balance > ForwardAgain) _direction = 1f;
            _drive = Mathf.Clamp01((_direction > 0f ? forward : reverse) * 4f);

            // Dopamine from the neurons that feel the bacterial lawn slows the motor circuit (basal slowing response).
            _dopamine = Mathf.Lerp(_dopamine, Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.FoodMechano) * 3f), 1f - Mathf.Exp(-dt / 1.5f));
            PharynxActivity = Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.Pharynx) * 10f + _bacteria);

            Behaviour = _direction < 0f ? "Reversing" : _motor.IsTurning ? "Turning sharply" : _dopamine > 0.35f ? "Slow, on food" : _drive > 0.6f ? "Crawling fast" : "Crawling forward";
            if (_wetness > 0.95f && _layout.IsSubmerged(_nodes[0])) Behaviour = _direction < 0f ? "Swimming backward" : "Swimming";
            Behaviour = Describe(Behaviour);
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
