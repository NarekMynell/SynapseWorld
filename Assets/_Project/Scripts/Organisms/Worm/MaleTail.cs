using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The tail of the male: the sense organs that know a mate by touch, and the muscles they end in. Between the two is
    // his own connectome (Cook et al. 2019); nothing here says what to do next.
    //   Senses: the nine pairs of rays feel her skin; the hook and the postcloacal sensilla feel the lips of her vulva; the
    //   cephalic CEM cells smell her (Barr & Garcia 2006; Narayan et al. 2016).
    //   Muscles: PVX and PVY, the interneurons that order him backward when the rays are touched (Sherlekar et al. 2013),
    //   are read together with the shared command cells. The hook and postcloacal neurons are the brake: without them a
    //   male backs past the vulva and does not stop there (Liu & Sternberg 1995). The protractor muscles push out the
    //   spicules.
    // The rest is mechanics: a fan that is pressed to her holds on to her, and slides along her only as he crawls; the
    // hook catches on the vulva; the spicules go in where there is an opening and lock there.
    internal sealed class MaleTail : IMaleTail
    {
        private const float ReceptorCurrent = 40f;
        private const float ScentCurrent = 40f;
        // The fan reaches this far beyond the body, mm.
        private const float FanReach = 0.045f;
        private const float Bend = 0.2f;
        private const float ContactSeconds = 0.35f;
        private const float TornApart = 0.2f;
        // Feeling of the vulva falls off with distance along her body; its lips and the stretch of his tail that carries
        // the hook and the postcloacal sensilla are some tens of micrometres long.
        private const float VulvaReach = 0.05f;
        // How much of the backing interneurons' activity counts as an order to the ventral cord, over what they show
        // without a mate (their noise averaged over a third of a second stays below it).
        private const float BackingShare = 0.8f;
        private const float BackingRest = 0.025f;
        private const float OrderSeconds = 0.3f;
        private const float HoldingActivity = 0.12f;
        // Activity of the hook and postcloacal neurons at which he begins to slow down, and at which he has stopped; the
        // rays alone bring them to 0.15.
        private const float BrakeOnset = 0.2f;
        private const float BrakeFull = 0.4f;
        private const float StillestStop = 0.93f;
        // Activity of the protractor muscles at which the spicules begin to come out, and at which they are fully out.
        private const float ProtractionOnset = 0.085f;
        private const float ProtractionFull = 0.14f;
        private const float ContractionSeconds = 0.5f;
        private const float EntryDistance = 0.032f;
        // Sperm reaches her 17 s after the spicules have gone in, and the mating ends at 90 s (Schindelman et al. 2006).
        private const float ReleaseSeconds = 17f;
        private const float PartingSeconds = 90f;
        // Until he mates again some 12 minutes pass (LeBoeuf et al. 2014); his answer to a mate comes back over that time.
        private const float RefractorySeconds = 720f;
        // What she gives off spreads by diffusion, so away from her it thins out as one over the distance; half of it is
        // left this far from her, mm.
        private const float ScentHalf = 1f;
        private const float HoldSpeed = 1.2f;

        private readonly INeuralNetwork _network;
        private readonly int[] _rays, _hook, _postcloacal, _spiculeSense, _scent, _backing, _protractor;
        private readonly float _gain;
        private IMate _mate;
        private float _contact, _atVulva, _refractory, _joined, _contraction, _order;
        private bool _delivered;
        private float _along;
        private Vector3 _onMate;
        private Vector3 _mateAxis;
        private float _mateRadius;

        public MaleTail(INeuralNetwork network, float gain)
        {
            _network = network;
            _gain = gain;
            var c = network.Connectome;
            _rays = CellGroups.OrEmpty(c, "mate.rays");
            _hook = CellGroups.OrEmpty(c, "mate.hook");
            _postcloacal = CellGroups.OrEmpty(c, "mate.postcloacal");
            _spiculeSense = CellGroups.OrEmpty(c, "mate.spicule");
            _scent = CellGroups.OrEmpty(c, "mate.scent");
            _backing = CellGroups.OrEmpty(c, "mate.backing");
            _protractor = CellGroups.OrEmpty(c, "mate.protractor");
        }

        public float Protraction { get; private set; }

        public bool Inserted { get; private set; }

        public IMate Partner => Inserted ? _mate : null;

        public float Readiness
        {
            get
            {
                var recovered = 1f - Mathf.Clamp01(_refractory / RefractorySeconds);
                return recovered * recovered;
            }
        }

        public string Condition => Inserted ? _delivered ? "joined to a mate, sperm delivered" : "joined to a mate"
            : _refractory > 0f ? $"has mated, ready again in {Mathf.CeilToInt(_refractory / 60f)} min" : "ready to mate";

        public float Backing { get; private set; }

        public float Scent { get; private set; }

        public float Contact => _contact;

        public float Stillness { get; private set; }

        public IReadOnlyList<int> Rays => _rays;

        public IReadOnlyList<int> Hook => _hook;

        public IReadOnlyList<int> Postcloacal => _postcloacal;

        public IReadOnlyList<int> Protractor => _protractor;

        public void Court(IMate nearest)
        {
            if (nearest != _mate) Part();
            _mate = nearest;
        }

        public void Sense(Vector3 head, Vector3 tail, float radius, float dt)
        {
            var fade = Mathf.Exp(-dt / ContactSeconds);
            _contact *= fade;
            _atVulva *= fade;
            _refractory = Mathf.Max(0f, _refractory - dt);
            Scent = 0f;
            if (_mate != null)
            {
                Find(head);
                Scent = ScentHalf / (ScentHalf + Mathf.Max(0f, Vector3.Distance(head, _onMate) - _mateRadius));
                Find(tail);
                var gap = Apart(tail - _onMate) - _mateRadius - radius;
                if (gap < FanReach) _contact = 1f;
                var off = (_along - 0.5f) * _mate.Length / VulvaReach;
                if (_contact > 0.5f) _atVulva = Mathf.Max(_atVulva, Mathf.Exp(-off * off));
            }

            var ready = _gain * Readiness;
            CellGroups.Drive(_network, _rays, ready * ReceptorCurrent * _contact);
            CellGroups.Drive(_network, _hook, ready * ReceptorCurrent * _atVulva);
            CellGroups.Drive(_network, _postcloacal, ready * ReceptorCurrent * _atVulva);
            CellGroups.Drive(_network, _spiculeSense, ready * ReceptorCurrent * 0.5f * Protraction);
            CellGroups.Drive(_network, _scent, ready * ScentCurrent * Scent);
        }

        public void Act(float dt)
        {
            _order = Mathf.Lerp(_order, CellGroups.MeanActivity(_network, _backing), 1f - Mathf.Exp(-dt / OrderSeconds));
            Backing = BackingShare * Mathf.Max(0f, _order - BackingRest);
            var atVulva = 0.5f * (CellGroups.MeanActivity(_network, _hook) + CellGroups.MeanActivity(_network, _postcloacal));
            Stillness = StillestStop * (Inserted ? 1f : Mathf.InverseLerp(BrakeOnset, BrakeFull, atVulva));
            _contraction = Mathf.Lerp(_contraction, CellGroups.MeanActivity(_network, _protractor), 1f - Mathf.Exp(-dt / ContractionSeconds));
            var push = Mathf.InverseLerp(ProtractionOnset, ProtractionFull, _contraction);
            Protraction = Mathf.MoveTowards(Protraction, push > 0f ? 1f : 0f, dt * (push > 0f ? 1.5f * push + 0.3f : 0.6f));

            var close = _mate != null && _contact > 0.5f && Mathf.Abs(_along - 0.5f) * _mate.Length < EntryDistance;
            // Once in, the spicules are locked: they hold until the mating is over, whatever the muscles do meanwhile.
            if (!Inserted)
            {
                if (!close || Protraction < 0.6f) return;
                Inserted = true;
                _delivered = false;
                _joined = 0f;
            }

            // Something has come between them, or one of them was carried off.
            if (_contact < TornApart)
            {
                Part();
                return;
            }

            Protraction = 1f;
            _joined += dt;
            if (!_delivered && _joined >= ReleaseSeconds)
            {
                _delivered = true;
                _mate.Inseminate();
            }

            if (_joined >= PartingSeconds) Part();
        }

        private void Part()
        {
            if (Inserted && _delivered) _refractory = RefractorySeconds;
            Inserted = false;
        }

        // Keeps a tail that is pressed to her on her, beside her body, and leaves it free to slide along it; with the
        // spicules in, it is held at the vulva. The rest of him is drawn after the tail: when she crawls, she tows him.
        public void Hold(Vector3[] nodes, float radius, float dt)
        {
            var holding = CellGroups.MeanActivity(_network, _rays) > HoldingActivity && _contact > 0.4f;
            if (_mate == null || !holding && !Inserted) return;
            var last = nodes.Length - 1;
            Find(nodes[last]);
            // Where he has stopped at the vulva, the hook catches on its lips and draws the tail onto it.
            var target = Inserted ? Middle() : Vector3.Lerp(_onMate, Middle(), Stillness / StillestStop * Mathf.Clamp01(_atVulva * 2f));
            var beside = Vector3.ProjectOnPlane(nodes[last] - target, _mateAxis);
            beside.y = 0f;
            beside = beside.sqrMagnitude > 1e-10f ? beside.normalized : Vector3.Cross(Vector3.up, _mateAxis).normalized;
            target += beside * (_mateRadius + radius * 0.7f);
            var pull = target - nodes[last];
            pull.y = 0f;
            pull = Vector3.ClampMagnitude(pull, HoldSpeed * dt);
            for (var i = 0; i <= last; i++) nodes[i] += pull;
        }

        public string Describe(string otherwise)
        {
            if (Inserted) return "Mating";
            if (Readiness < 0.5f) return otherwise;
            if (_atVulva > 0.4f) return Protraction > 0.2f ? "At the vulva, spicules out" : "At the vulva";
            return _contact > 0.5f ? Backing > 0.02f ? "Backing along a mate" : "Feeling a mate" : otherwise;
        }

        // How far the tail has to reach. On rough ground the two lie at different heights, and a tail bends up and down to
        // her more easily than it stretches.
        private static float Apart(Vector3 offset)
        {
            offset.y *= Bend;
            return offset.magnitude;
        }

        private Vector3 Middle() => _mate.Nodes[_mate.Nodes.Count / 2];

        // The point of her body nearest to a point.
        private void Find(Vector3 from)
        {
            var nodes = _mate.Nodes;
            var last = nodes.Count - 1;
            var best = float.MaxValue;
            for (var i = 0; i < last; i++)
            {
                var ab = nodes[i + 1] - nodes[i];
                var t = Mathf.Clamp01(Vector3.Dot(from - nodes[i], ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                var on = nodes[i] + ab * t;
                var d = Apart(from - on);
                if (d >= best) continue;
                best = d;
                _onMate = on;
                _mateAxis = ab.sqrMagnitude > 1e-10f ? ab.normalized : Vector3.forward;
                _along = (i + t) / last;
                _mateRadius = Mathf.Lerp(_mate.Radii[i], _mate.Radii[i + 1], t);
            }
        }
    }
}
