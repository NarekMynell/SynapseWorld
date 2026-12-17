using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;
using Random = System.Random;

namespace SynapseWorld.Organisms.Worm
{
    // Caenorhabditis elegans on a moist substrate.
    // Body: a 24-segment centreline driven by preferred curvature; its motion is the force-free solution of resistive
    // force theory (tangential and normal drag Ct, Cn), so undulation propels the worm only as far as the substrate's
    // drag anisotropy allows (Cn/Ct ~ 40 on wet agar or soil, ~1.5 in water).
    // Nervous system: the full graded connectome with channel noise. Sensory transduction writes currents into the
    // identified sensory neurons. Nothing here chooses a behaviour: direction is the balance of the command
    // interneurons (AVB, PVC against AVA, AVD, AVE), which noise tips over now and then as in the animal (Roberts et
    // al. 2016); speed follows the winning command and is slowed by the dopamine neurons that feel a bacterial lawn
    // (Sawin et al. 2000); the head bends with the head muscles of the connectome.
    // The one stand-in is the rhythm of the ventral cord: a travelling wave whose wavelength and frequency adapt to
    // drag (Fang-Yen et al. 2010). The bending it produces is fed back as proprioceptive current into the B-type
    // motor neurons while the worm moves forward (Wen et al. 2012) and the A-type ones while it backs up (Gao et al.
    // 2018), so the motor circuit supports whichever command is running, as it does through their gap junctions.
    // What the two sexes do not share is in HermaphroditeModel and MaleModel.
    internal abstract class WormModel : IOrganismModel, IWormPose, IWormBody
    {
        private const int Segments = 24;
        private const float BodyRadius = 0.04f;
        // The reconstruction reaches out to this far across the body; cells are fitted inside the simulated body.
        private const float FrameReach = 0.08f;
        private const float Gravity = 9810f;
        private const float FallGap = 0.3f;
        private const float InsideBody = 0.82f;
        private const float CrawlFrequency = 0.45f;
        private const float SwimFrequency = 1.9f;
        private const float CrawlWavelength = 0.62f;
        private const float SwimWavelength = 1.5f;
        private const float CrawlCurvature = 7.5f;
        private const float SwimCurvature = 4.5f;
        private const float MuscleSeconds = 0.08f;
        private const float BodySubstep = 1f / 120f;
        private const float SteeringGain = 22f;
        private const float HeadMuscleGain = 14f;
        // Receptor current of a fully stimulated mechanoreceptor or nociceptor: enough to depolarise the cell by about
        // 30 mV in this network, the size of a saturating receptor potential.
        private const float ReceptorCurrent = 40f;
        // Stretch current into the motor neurons that carry the wave: it rises and falls with the bend beside the cell.
        private const float StretchCurrent = 8f;
        // Current of the dopaminergic neurons that feel the texture of a bacterial lawn, on a full lawn.
        private const float LawnTextureCurrent = 6f;
        // How strongly the end of the body that runs into something feels it, as a share of a saturating touch.
        private const float ObstacleTouch = 0.8f;
        // A gentle touch already saturates the touch receptors; half of the full answer at this share of the tool's force.
        private const float GentleHalfForce = 0.1f;
        private const float GroundRefreshSeconds = 0.1f;
        // Ascaroside levels, nM, below which changes are not felt: males answer ascr#3 from 1 pM (Srinivasan et al. 2008),
        // ASK is counted from 10 pM and ADL from 100 nM; receptor adaptation, s.
        private const float AskFloor = 0.01f;
        private const float AdlFloor = 100f;
        private const float PheromoneAdaptSeconds = 5f;
        // Ascarosides at the nose are read ten times a second, faster than any receptor of theirs answers.
        private const float ScentSampleSeconds = 0.1f;
        // A rise this steep within one body width is a wall, not a slope.
        private const float WallRise = 0.3f;
        // How steeply the body can lie, as rise over its own length. The rest of the length lies along the ground, so the
        // animal is as long on a slope as on the flat.
        private const float SteepestLie = 0.85f;
        // A surface turned this far from level stands in the way of the flank instead of carrying it.
        private const float FlankNormal = 0.55f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IPheromoneRelease _pheromones;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly SpeciesDefinition _species;
        private readonly ISurface _surface;
        private readonly float _length;
        private readonly float _segment;
        private readonly Vector3[] _nodes = new Vector3[Segments + 1];
        private readonly Vector3[] _previous = new Vector3[Segments + 1];
        private readonly Vector2[] _shape = new Vector2[Segments + 1];
        private readonly Vector2[] _aligned = new Vector2[Segments + 1];
        private readonly float[] _curvature = new float[Segments + 1];
        private readonly float[] _radii = new float[Segments + 1];
        private float _fallSpeed;
        private readonly float[] _groundOffset = new float[Segments + 1];
        // Height of the body over each node of it, and how far apart along the ground the nodes are because of it.
        private readonly float[] _lie = new float[Segments + 1];
        private readonly float[] _run = new float[Segments];
        // Where each node was when the way was last known to be free.
        private readonly Vector3[] _clear = new Vector3[Segments + 1];
        private const int SharedReadings = 9;
        private readonly List<SensorReading> _readings = new List<SensorReading>();
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly WormNeurons _cells;
        private SensoryFilter _saltFilter, _awcFilter, _awaFilter, _awbFilter, _thermoFilter, _co2Filter, _lightFilter, _askFilter, _adlFilter;
        private float _phase;
        private float _direction = 1f;
        private float _steer;
        private float _balance;
        private float _dopamine;
        private float _tempo = 1f;
        private float _speed;
        private float _drive;
        private float _touchAnteriorLevel, _touchPosteriorLevel, _harshLevel, _noseLevel, _vibration;
        private float _bacteria;
        private float _groundTimer;
        private float _scentTimer;
        private float _pendingBody;
        private float _wetness;
        private float _cultivation = 20f;

        protected WormModel(INeuralNetwork network, IEnvironmentProbe probe, IPheromoneRelease pheromones, IHabitatLayout layout, IHabitatItems items, ISurface surface,
            SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
        {
            _network = network;
            _probe = probe;
            _pheromones = pheromones;
            _layout = layout;
            _items = items;
            _species = species;
            _surface = surface;
            // Placement only: which way the animal happens to point when it is set down.
            var placement = new Random(seed);
            for (var i = 0; i < SharedReadings; i++) _readings.Add(default);
            _length = species.BodyLength;
            _segment = _length / Segments;

            _cells = new WormNeurons(network.Connectome);
            _channels.Add(new NeuralChannel("Touch receptors", "ALM, AVM, PLM, PVM", NeuralChannelKind.Sensory, Concat(_cells.TouchAnterior, _cells.TouchPosterior)));
            _channels.Add(new NeuralChannel("Chemosensory", "ASE, AWA, AWC, ASK", NeuralChannelKind.Sensory, Concat(_cells.SaltOn, _cells.SaltOff, _cells.Awa, _cells.Awc, _cells.Ask)));
            _channels.Add(new NeuralChannel("Nociceptors", "ASH, ADL", NeuralChannelKind.Sensory, Concat(_cells.Ash, _cells.Adl)));
            _channels.Add(new NeuralChannel("Thermosensory", "AFD", NeuralChannelKind.Sensory, _cells.Afd));
            _channels.Add(new NeuralChannel("Forward command", "AVB, PVC", NeuralChannelKind.Central, _cells.Forward));
            _channels.Add(new NeuralChannel("Reversal command", "AVA, AVD, AVE", NeuralChannelKind.Central, _cells.Reverse));
            _channels.Add(new NeuralChannel("Head motor", "SMD, RMD", NeuralChannelKind.Motor, Concat(_cells.SteerDorsal, _cells.SteerVentral)));
            _channels.Add(new NeuralChannel("B motor neurons", "DB, VB, forward", NeuralChannelKind.Motor, Concat(_cells.DorsalB, _cells.VentralB)));
            _channels.Add(new NeuralChannel("A motor neurons", "DA, VA, backward", NeuralChannelKind.Motor, Concat(_cells.DorsalA, _cells.VentralA)));
            _channels.Add(new NeuralChannel("Head muscles", "anterior body wall", NeuralChannelKind.Motor, Concat(_cells.HeadDorsal, _cells.HeadVentral)));
            _channels.Add(new NeuralChannel("Dopamine neurons", "CEP, ADE, PDE", NeuralChannelKind.Central, _cells.FoodMechano));

            var angle = (float)(placement.NextDouble() * Math.PI * 2.0);
            var forward = heading ?? new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            for (var i = 0; i <= Segments; i++)
            {
                var s = (float)i / Segments;
                // Adult hermaphrodite: blunt nose, widest at mid-body, tail drawn out to a spike.
                var nose = Mathf.SmoothStep(0.5f, 1f, Mathf.InverseLerp(0f, 0.14f, s));
                var tail = s > 0.72f ? Mathf.Pow(1f - (s - 0.72f) / 0.28f, 1.3f) * 0.94f + 0.06f : 1f;
                _radii[i] = BodyRadius * Girdle * nose * tail * (1f + 0.08f * Mathf.Sin(Mathf.PI * s));
                _nodes[i] = position - forward * (s * _length);
                _groundOffset[i] = _surface.Ground(_nodes[i] + Vector3.up * 2f, 4f);
                _nodes[i].y = _groundOffset[i] + _radii[i];
            }

            for (var i = 0; i < Segments; i++) _run[i] = _segment;
            _phase = (float)placement.NextDouble() * Mathf.PI * 2f;
            for (var i = 0; i < 20; i++) LieOnGround(0f);
            Array.Copy(_nodes, _clear, _nodes.Length);
        }

        // Thickness of the body against the hermaphrodite's.
        public abstract float Girdle { get; }

        public abstract float CuticleCue { get; }

        public float Length => _length;

        public virtual string Condition => string.Empty;

        // Reversal drive from cells the other sex does not have.
        protected virtual float ExtraReversal => 0f;

        // Command balance (forward minus reversal activity) at which a reversal ends; it starts at zero. The margin
        // stands in for the plateau that keeps the backward command neurons active for a second or two.
        protected virtual float ForwardAgain => 0.02f;

        // Steady current in the B-type neurons while the wave runs forward, pA. Through their gap junctions with AVB it
        // holds the forward command up, by 0.028 of the command balance per pA.
        protected virtual float ForwardHoldCurrent => 0.4f;

        // How much of the crawling is held back, 0..1.
        protected virtual float Stillness => 0f;

        // Ascarosides given off, attomoles a second, spread over the body.
        protected virtual float AscarosideRelease => 0f;

        // How strongly ASK and ADL answer ascarosides, against the male's ASK and the hermaphrodite's ADL.
        protected abstract float AskShare { get; }

        protected abstract float AdlShare { get; }

        // Ascarosides in the water of the ground at the nose, nM.
        protected float Ascaroside { get; private set; }

        protected virtual void SenseMore(float dt)
        {
        }

        protected virtual void ActMore(float dt)
        {
        }

        // A last word on where the body is, after it has moved.
        protected virtual void HoldBody(Vector3[] nodes, float dt)
        {
        }

        protected virtual string Describe(string behaviour) => behaviour;

        // Level direction of the body at a node, toward the head.
        protected Vector3 AxisAt(int node)
        {
            var axis = _nodes[Mathf.Max(0, node - 1)] - _nodes[Mathf.Min(Segments, node + 1)];
            axis.y = 0f;
            return axis.sqrMagnitude > 1e-10f ? axis.normalized : Vector3.forward;
        }

        protected void AddChannel(NeuralChannel channel) => _channels.Add(channel);

        protected void AddReading(SensorReading reading) => _readings.Add(reading);

        public Vector3 Position => _nodes[Segments / 2];

        public Quaternion Rotation => Quaternion.LookRotation(Heading, Vector3.up);

        public Vector3 Heading => (_nodes[0] - _nodes[2]).sqrMagnitude > 1e-10f ? (_nodes[0] - _nodes[2]).normalized : Vector3.forward;

        public float Speed => _speed;

        public string Behaviour { get; private set; } = "Crawling forward";

        public Bounds Bounds
        {
            get
            {
                var b = new Bounds(_nodes[0], Vector3.one * 0.2f);
                for (var i = 1; i <= Segments; i++) b.Encapsulate(_nodes[i]);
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

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            var gain = _species.SensoryGain;
            var head = _nodes[0];
            var env = _probe.Sample(head);
            var taste = _probe.Taste(head);
            _wetness = env.Submerged ? 1f : taste.Moisture;
            _bacteria = taste.Bacteria;

            // ASE: ASEL depolarises to rising NaCl, ASER to falling (Suzuki et al. 2008).
            var salt = _saltFilter.LogContrast(taste.Salt, 1f, 4f, dt);
            CellGroups.Drive(_network, _cells.SaltOn, gain * 30f * Mathf.Max(0f, salt));
            CellGroups.Drive(_network, _cells.SaltOff, gain * 30f * Mathf.Max(0f, -salt));

            // AWA (diacetyl): ON; AWC (isoamyl alcohol, benzaldehyde): OFF cell, excited by odour removal (Chalasani 2007).
            var awa = _awaFilter.LogContrast(_probe.Odor(Odorant.Diacetyl, head), 0.001f, 6f, dt);
            CellGroups.Drive(_network, _cells.Awa, gain * 25f * Mathf.Max(0f, awa));
            var awcOdor = _probe.Odor(Odorant.IsoamylAlcohol, head) + _probe.Odor(Odorant.Benzaldehyde, head);
            var awc = _awcFilter.LogContrast(awcOdor, 0.001f, 4f, dt);
            CellGroups.Drive(_network, _cells.Awc, gain * 25f * Mathf.Max(0f, -awc));
            var awb = _awbFilter.LogContrast(_probe.Odor(Odorant.Nonanone, head), 0.001f, 4f, dt);
            CellGroups.Drive(_network, _cells.Awb, gain * 25f * Mathf.Max(0f, awb));

            // ASH/ADL nociception: hyperosmotic salt, quinine, acid, heavy nose touch; LITE-1 light avoidance.
            var noxious = Mathf.Clamp01(Mathf.Max(0f, taste.Salt - 400f) / 600f + taste.Bitter / 5f + taste.Acid / 50f);
            var lightLevel = env.Light.Weighted(1f, 0.3f, 0.02f, 0f);
            var light = Mathf.Max(0f, _lightFilter.LogContrast(lightLevel, 0.5f, 20f, dt)) + Mathf.Clamp01(lightLevel / 40f);
            CellGroups.Drive(_network, _cells.Ash, gain * ReceptorCurrent * Mathf.Max(noxious, _noseLevel));
            CellGroups.Drive(_network, _cells.Light, gain * 12f * light);

            // Ascarosides in the water of the ground. ASK is an OFF cell: its calcium falls when they come and rises when
            // they go (Macosko et al. 2009), and with CEM it draws males to hermaphrodites (Srinivasan et al. 2008). ADL
            // drives the hermaphrodite away from them (Jang et al. 2012), but only at the levels of a crowd, a hundred times
            // those that draw males; ASK and ADL are driven once, each by what reaches it.
            _scentTimer -= dt;
            if (_scentTimer <= 0f)
            {
                _scentTimer = ScentSampleSeconds;
                Ascaroside = _probe.Ascaroside(head);
            }

            var ask = _askFilter.LogContrast(Ascaroside, AskFloor, PheromoneAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Ask, gain * (12f * light + AskShare * 25f * Mathf.Max(0f, -ask)));
            var adl = _adlFilter.LogContrast(Ascaroside, AdlFloor, PheromoneAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Adl, gain * (ReceptorCurrent * noxious + AdlShare * 25f * Mathf.Max(0f, adl)));

            // AFD: responds to warming above T* = cultivation temperature - 2 C (Clark et al. 2006).
            var warming = _thermoFilter.Change(env.Temperature, 10f, dt);
            var above = env.Temperature > _cultivation - 2f ? 1f : 0.2f;
            CellGroups.Drive(_network, _cells.Afd, gain * 25f * Mathf.Max(0f, warming) * above);

            // URX, AQR, PQR: tonic above ~15% O2; BAG: CO2 rise.
            CellGroups.Drive(_network, _cells.Oxygen, gain * 2f * Mathf.Max(0f, env.Oxygen - 15f));
            var co2 = _co2Filter.LogContrast(_probe.Odor(Odorant.CarbonDioxide, head), 50f, 5f, dt);
            CellGroups.Drive(_network, _cells.Co2, gain * 25f * Mathf.Max(0f, co2));

            // Food: dopaminergic mechanosensory neurons and ASI/ADF/ASG sense bacteria.
            CellGroups.Drive(_network, _cells.FoodMechano, gain * LawnTextureCurrent * _bacteria);
            CellGroups.Drive(_network, _cells.FoodChemo, gain * 10f * _bacteria);

            // Mechanoreceptors: tool touches decay over ~0.4 s; plate taps reach every touch receptor.
            _vibration = env.Vibration;
            var tap = Mathf.Clamp01(_vibration / 5f);
            CellGroups.Drive(_network, _cells.TouchAnterior, gain * ReceptorCurrent * Mathf.Max(_touchAnteriorLevel, tap));
            CellGroups.Drive(_network, _cells.TouchPosterior, gain * ReceptorCurrent * Mathf.Max(_touchPosteriorLevel, tap));
            CellGroups.Drive(_network, _cells.Flp, gain * ReceptorCurrent * Mathf.Max(_noseLevel, _harshLevel));
            CellGroups.Drive(_network, _cells.Pvd, gain * ReceptorCurrent * _harshLevel);
            CellGroups.Drive(_network, _cells.NoseTip, gain * ReceptorCurrent * _noseLevel);
            var decay = Mathf.Exp(-dt / 0.4f);
            _touchAnteriorLevel *= decay;
            _touchPosteriorLevel *= decay;
            _harshLevel *= decay;
            _noseLevel *= decay;

            // Proprioception: the motor neurons that carry the running rhythm sense the bending of the body beside them.
            var forwards = _direction > 0f;
            Proprioception(_cells.DorsalB, 0.2f, 0.65f, forwards ? 1f : 0f, 1f, ForwardHoldCurrent);
            Proprioception(_cells.VentralB, 0.12f, 0.75f, forwards ? 1f : 0f, -1f, ForwardHoldCurrent);
            Proprioception(_cells.DorsalA, 0.15f, 0.7f, forwards ? 0f : 1f, 1f, 0f);
            Proprioception(_cells.VentralA, 0.1f, 0.8f, forwards ? 0f : 1f, -1f, 0f);

            // Metabolic rate, and with it the tempo of muscle, roughly doubles for every 10 C (Q10 about 2).
            _tempo = Mathf.Pow(2f, (Mathf.Clamp(env.Temperature, 8f, 32f) - 20f) / 10f);

            _readings[0] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(10f, 35f, env.Temperature));
            _readings[1] = new SensorReading("NaCl", taste.Salt, "mM", Mathf.Clamp01(taste.Salt / 200f));
            _readings[2] = new SensorReading("Diacetyl", _probe.Odor(Odorant.Diacetyl, head), "ppm", Mathf.Clamp01(_probe.Odor(Odorant.Diacetyl, head) * 4f));
            _readings[3] = new SensorReading("Bacteria", _bacteria, "", _bacteria);
            _readings[4] = new SensorReading("Oxygen", env.Oxygen, "%", env.Oxygen / 21f);
            _readings[5] = new SensorReading("CO2", _probe.Odor(Odorant.CarbonDioxide, head), "ppm", Mathf.Clamp01(_probe.Odor(Odorant.CarbonDioxide, head) / 3000f));
            _readings[6] = new SensorReading("UV + blue", lightLevel, "W/m²", Mathf.Clamp01(lightLevel / 60f));
            _readings[7] = new SensorReading("Vibration", _vibration, "mm/s", Mathf.Clamp01(_vibration / 10f));
            _readings[8] = new SensorReading("Ascarosides", Ascaroside * 1000f, "pM", Mathf.Clamp01(Mathf.Log10(1f + Ascaroside * 1000f) / 3f));
            _readings.RemoveRange(SharedReadings, _readings.Count - SharedReadings);
            SenseMore(dt);
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            ActMore(dt);
            Decide(dt);
            _pendingBody += dt;
            while (_pendingBody >= BodySubstep)
            {
                StepBody(BodySubstep);
                HoldBody(_nodes, BodySubstep);
                _pendingBody -= BodySubstep;
            }

            _groundTimer -= dt;
            if (_groundTimer <= 0f)
            {
                _groundTimer = GroundRefreshSeconds;
                KeepOutOfThings();
                RefreshGround();
            }

            LieOnGround(dt);
            Feed(dt);
            Excrete(dt);
        }

        public void Touch(Vector3 point, float force)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i <= Segments; i++)
            {
                var d = (point - _nodes[i]).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            var s = (float)best / Segments;
            var gentle = force / (force + GentleHalfForce);
            _harshLevel = Mathf.Max(_harshLevel, Mathf.InverseLerp(0.4f, 0.7f, force));
            if (s < 0.08f) _noseLevel = Mathf.Max(_noseLevel, gentle);
            else if (s < 0.55f) _touchAnteriorLevel = Mathf.Max(_touchAnteriorLevel, gentle);
            else _touchPosteriorLevel = Mathf.Max(_touchPosteriorLevel, gentle);
        }

        public float Girth => BodyRadius;

        public int Outline(Vector3[] points)
        {
            var count = Mathf.Min(points.Length, Segments / 2 + 1);
            for (var i = 0; i < count; i++) points[i] = _nodes[Mathf.Min(Segments, i * 2)];
            return count;
        }

        // Worms crawl over one another.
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
                var s = Mathf.Clamp01((b.z - head) / span) * Segments;
                var i = Mathf.Min((int)s, Segments - 1);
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

            // Head and neck: the head motor neurons, and the anterior body-wall muscles they and the rest of the
            // connectome drive. A strong one-sided pull is a deep bend, which is how the worm turns sharply.
            var motor = (CellGroups.MeanActivity(_network, _cells.SteerDorsal) - CellGroups.MeanActivity(_network, _cells.SteerVentral)) * SteeringGain;
            var muscle = (CellGroups.MeanActivity(_network, _cells.HeadDorsal) - CellGroups.MeanActivity(_network, _cells.HeadVentral)) * HeadMuscleGain;
            _steer = Mathf.Lerp(_steer, Mathf.Clamp(motor + muscle, -1.6f, 1.6f), 1f - Mathf.Exp(-dt / 0.5f));

            // Dopamine from the neurons that feel the bacterial lawn slows the motor circuit (basal slowing response).
            _dopamine = Mathf.Lerp(_dopamine, Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.FoodMechano) * 3f), 1f - Mathf.Exp(-dt / 1.5f));
            PharynxActivity = Mathf.Clamp01(CellGroups.MeanActivity(_network, _cells.Pharynx) * 10f + _bacteria);

            var turning = Mathf.Abs(_steer) > 0.9f;
            Behaviour = _direction < 0f ? "Reversing" : turning ? "Turning sharply" : _dopamine > 0.35f ? "Slow, on food" : _drive > 0.6f ? "Crawling fast" : "Crawling forward";
            if (_wetness > 0.95f && _layout.IsSubmerged(_nodes[0])) Behaviour = _direction < 0f ? "Swimming backward" : "Swimming";
            Behaviour = Describe(Behaviour);
        }

        private float Curvature(float s)
        {
            var index = Mathf.Clamp(Mathf.RoundToInt(s * Segments), 1, Segments - 1);
            return _curvature[index] / CrawlCurvature;
        }

        private void StepBody(float dt)
        {
            var swim = _layout.IsSubmerged(_nodes[0]) ? 1f : Mathf.Clamp01((_wetness - 0.9f) * 10f);
            var dragRatio = Mathf.Lerp(40f, 1.5f, swim);
            var frequency = Mathf.Lerp(CrawlFrequency, SwimFrequency, swim);
            var wavelength = Mathf.Lerp(CrawlWavelength, SwimWavelength, swim);
            var amplitude = Mathf.Lerp(CrawlCurvature, SwimCurvature, swim) / _length;
            var vigour = Mathf.Lerp(0.5f, 1.2f, _drive) * (1f - 0.65f * _dopamine) * (1f - Stillness) * _tempo;

            _phase += 2f * Mathf.PI * frequency * vigour * dt;
            var k = 2f * Mathf.PI / wavelength;
            for (var i = 1; i < Segments; i++)
            {
                var s = (float)i / Segments;
                var target = amplitude * Mathf.Sin(_phase - _direction * k * s);
                if (s < 0.45f) target += _steer * amplitude * 1.1f * (1f - s / 0.45f);
                _curvature[i] += (target - _curvature[i]) * (1f - Mathf.Exp(-dt / MuscleSeconds));
            }

            BuildShape();
            AlignShape();
            var (velocity, spin, centre) = SolveRigidMotion(dragRatio, dt);
            var rotation = spin * dt;
            var cos = Mathf.Cos(rotation);
            var sin = Mathf.Sin(rotation);
            var before = _nodes[0];
            Array.Copy(_nodes, _previous, _nodes.Length);
            for (var i = 0; i <= Segments; i++)
            {
                var r = _aligned[i] - centre;
                var rotated = new Vector2(r.x * cos - r.y * sin, r.x * sin + r.y * cos);
                var p = centre + rotated + velocity * dt;
                _nodes[i] = new Vector3(p.x, _nodes[i].y, p.y);
            }

            StopAtWalls();
            KeepInside();
            _speed = Mathf.Lerp(_speed, Vector3.Distance(before, _nodes[0]) / dt, 0.05f);
        }

        // Centreline from curvature in the body frame, head at the origin pointing along +x.
        private void BuildShape()
        {
            var angle = 0f;
            _shape[0] = Vector2.zero;
            for (var i = 0; i < Segments; i++)
            {
                angle += _curvature[i] * _segment;
                _shape[i + 1] = _shape[i] + new Vector2(-Mathf.Cos(angle), -Mathf.Sin(angle)) * _run[i];
            }
        }

        // Places the new shape where it best overlaps the current body (2-D Kabsch fit).
        private void AlignShape()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            for (var i = 0; i <= Segments; i++)
            {
                a += new Vector2(_nodes[i].x, _nodes[i].z);
                b += _shape[i];
            }

            a /= Segments + 1;
            b /= Segments + 1;
            float sxx = 0f, sxy = 0f;
            for (var i = 0; i <= Segments; i++)
            {
                var p = _shape[i] - b;
                var q = new Vector2(_nodes[i].x, _nodes[i].z) - a;
                sxx += p.x * q.x + p.y * q.y;
                sxy += p.x * q.y - p.y * q.x;
            }

            var theta = Mathf.Atan2(sxy, sxx);
            var cos = Mathf.Cos(theta);
            var sin = Mathf.Sin(theta);
            for (var i = 0; i <= Segments; i++)
            {
                var p = _shape[i] - b;
                _aligned[i] = a + new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
            }
        }

        // Rigid translation and rotation that make the total resistive force and torque on the body vanish.
        private (Vector2 Velocity, float Spin, Vector2 Centre) SolveRigidMotion(float dragRatio, float dt)
        {
            var centre = Vector2.zero;
            for (var i = 0; i <= Segments; i++) centre += _aligned[i];
            centre /= Segments + 1;

            double a11 = 0, a12 = 0, a13 = 0, a22 = 0, a23 = 0, a33 = 0, b1 = 0, b2 = 0, b3 = 0;
            for (var i = 0; i <= Segments; i++)
            {
                var previous = new Vector2(_nodes[i].x, _nodes[i].z);
                var u = (_aligned[i] - previous) / dt;
                var t = (_aligned[Mathf.Max(i - 1, 0)] - _aligned[Mathf.Min(i + 1, Segments)]).normalized;
                var n = new Vector2(-t.y, t.x);
                var r = _aligned[i] - centre;
                var w = new Vector2(-r.y, r.x);
                // M = t t^T + K n n^T (Ct = 1).
                double m11 = t.x * t.x + dragRatio * n.x * n.x;
                double m12 = t.x * t.y + dragRatio * n.x * n.y;
                double m22 = t.y * t.y + dragRatio * n.y * n.y;
                var mu = new Vector2((float)(m11 * u.x + m12 * u.y), (float)(m12 * u.x + m22 * u.y));
                var mw = new Vector2((float)(m11 * w.x + m12 * w.y), (float)(m12 * w.x + m22 * w.y));
                a11 += m11;
                a12 += m12;
                a22 += m22;
                a13 += mw.x;
                a23 += mw.y;
                a33 += r.x * mw.y - r.y * mw.x;
                b1 -= mu.x;
                b2 -= mu.y;
                b3 -= r.x * mu.y - r.y * mu.x;
            }

            // Symmetric 3x3 system [a11 a12 a13; a12 a22 a23; a13 a23 a33] x = b, solved by Cramer's rule.
            var det = a11 * (a22 * a33 - a23 * a23) - a12 * (a12 * a33 - a23 * a13) + a13 * (a12 * a23 - a22 * a13);
            if (Math.Abs(det) < 1e-12) return (Vector2.zero, 0f, centre);
            var vx = (b1 * (a22 * a33 - a23 * a23) - a12 * (b2 * a33 - a23 * b3) + a13 * (b2 * a23 - a22 * b3)) / det;
            var vy = (a11 * (b2 * a33 - a23 * b3) - b1 * (a12 * a33 - a23 * a13) + a13 * (a12 * b3 - b2 * a13)) / det;
            var om = (a11 * (a22 * b3 - b2 * a23) - a12 * (a12 * b3 - b2 * a13) + b1 * (a12 * a23 - a22 * a13)) / det;
            return (new Vector2((float)vx, (float)vy), (float)om, centre);
        }

        // The worm climbs slopes but not walls: a stone or a stem in the way of its leading end stops it there, and
        // that end feels it, the nose when it crawls forward and the tail when it backs.
        private void StopAtWalls()
        {
            var lead = _direction > 0f ? 0 : Segments;
            var was = _previous[lead];
            var moved = new Vector3(_nodes[lead].x - was.x, 0f, _nodes[lead].z - was.z);
            if (moved.sqrMagnitude < 1e-10f) return;
            var ahead = _nodes[lead] + moved.normalized * (BodyRadius * 2f);
            var rise = _surface.Ground(new Vector3(ahead.x, was.y, ahead.z), 1.2f) - (was.y - _radii[lead]);
            if (rise < WallRise) return;
            Array.Copy(_previous, _nodes, _nodes.Length);
            Bump(lead, ObstacleTouch);
        }

        private void Bump(int end, float level)
        {
            if (end == 0) _noseLevel = Mathf.Max(_noseLevel, level);
            else _touchPosteriorLevel = Mathf.Max(_touchPosteriorLevel, level);
        }

        private void KeepInside()
        {
            var bounds = _layout.Interior;
            var margin = 0.5f;
            for (var end = 0; end <= Segments; end += Segments)
            {
                var push = Vector3.zero;
                if (_nodes[end].x < bounds.min.x + margin) push.x = bounds.min.x + margin - _nodes[end].x;
                if (_nodes[end].x > bounds.max.x - margin) push.x = bounds.max.x - margin - _nodes[end].x;
                if (_nodes[end].z < bounds.min.z + margin) push.z = bounds.min.z + margin - _nodes[end].z;
                if (_nodes[end].z > bounds.max.z - margin) push.z = bounds.max.z - margin - _nodes[end].z;
                if (push == Vector3.zero) continue;
                for (var i = 0; i <= Segments; i++) _nodes[i] += push;
                Bump(end, ObstacleTouch);
            }
        }

        private void RefreshGround()
        {
            for (var i = 0; i <= Segments; i++) _groundOffset[i] = _surface.Ground(_nodes[i], 1.2f);
        }

        // The flanks of a crawling worm slide along a pebble or a twig; they do not climb over it sideways or pass
        // through it. A node that has come up against something steep since the last look is put back beside it.
        private void KeepOutOfThings()
        {
            for (var i = 0; i <= Segments; i++)
            {
                if (_surface.Sweep(_clear[i], _nodes[i], _radii[i] * 0.8f, out var reached, out var contact) && contact.Normal.y < FlankNormal)
                {
                    var rest = Vector3.ProjectOnPlane(_nodes[i] - reached, contact.Normal);
                    _nodes[i] = new Vector3(reached.x + rest.x, _nodes[i].y, reached.z + rest.z);
                    if (i == 0 || i == Segments)
                    {
                        // Running head-on into something is felt; brushing past it hardly is.
                        var press = Mathf.Max(0f, -Vector3.Dot(i == 0 ? AxisAt(0) : -AxisAt(Segments), contact.Normal));
                        Bump(i, ObstacleTouch * press * press);
                    }
                }

                _clear[i] = _nodes[i];
            }
        }

        // The body lies on the ground by its weight and cannot be stretched. Where the ground drops or rises faster than
        // the body can bend, the body bridges it: each node is at least as high as its neighbours allow, and the nodes
        // come closer together along the ground by as much as they differ in height.
        private void LieOnGround(float dt)
        {
            var steepest = SteepestLie * _segment;
            for (var i = 0; i <= Segments; i++)
            {
                var n = _nodes[i];
                var surface = _groundOffset[i];
                if (_layout.IsInPool(n.x, n.z)) surface = Mathf.Max(surface, _layout.WaterLevel - 0.02f);
                _lie[i] = surface + _radii[i];
            }

            for (var i = 1; i <= Segments; i++) _lie[i] = Mathf.Max(_lie[i], _lie[i - 1] - steepest);
            for (var i = Segments - 1; i >= 0; i--) _lie[i] = Mathf.Max(_lie[i], _lie[i + 1] - steepest);

            // With nothing under any part of it (the thing it lay on was taken away) the worm falls, with nothing to slow
            // it but gravity; otherwise it settles onto the ground.
            var gap = float.MaxValue;
            for (var i = 0; i <= Segments; i++) gap = Mathf.Min(gap, _nodes[i].y - _lie[i]);
            _fallSpeed = gap > FallGap && dt > 0f ? _fallSpeed + Gravity * dt : 0f;
            var drop = Mathf.Min(_fallSpeed * dt, Mathf.Max(0f, gap));
            for (var i = 0; i <= Segments; i++)
            {
                var y = _fallSpeed > 0f ? _nodes[i].y - drop : Mathf.Lerp(_nodes[i].y, _lie[i], 0.35f);
                _nodes[i].y = y;
            }

            for (var i = 0; i < Segments; i++)
            {
                var rise = Mathf.Min(Mathf.Abs(_nodes[i + 1].y - _nodes[i].y), 0.98f * _segment);
                _run[i] = Mathf.Sqrt(_segment * _segment - rise * rise);
            }
        }

        private void Proprioception(int[] cells, float from, float span, float gate, float sign, float steady)
        {
            for (var i = 0; i < cells.Length; i++)
            {
                var bend = sign * Curvature(from + span * i / Mathf.Max(1, cells.Length - 1));
                _network.SetDrive(cells[i], gate * (steady + StretchCurrent * Mathf.Clamp(bend, -1f, 1f)));
            }
        }

        private void Feed(float dt)
        {
            if (_bacteria < 0.1f) return;
            if (_items.TryFind(_nodes[0], 0.5f, out var item) && item.Substance.Bacteria > 0f) item.Consume(dt * 0.00002f * PharynxActivity);
        }

        // Ascarosides leave the body into the water of the ground under it, a share at every node.
        private void Excrete(float dt)
        {
            var each = AscarosideRelease * dt / _nodes.Length;
            if (each <= 0f || _wetness <= 0f) return;
            for (var i = 0; i < _nodes.Length; i++) _pheromones.Release(_nodes[i], each);
        }

        private static int[] Concat(params int[][] groups)
        {
            var list = new List<int>();
            foreach (var g in groups) list.AddRange(g);
            return list.ToArray();
        }
    }
}
