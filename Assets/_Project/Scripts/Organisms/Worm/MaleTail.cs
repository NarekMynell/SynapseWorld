using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The tail of the male: the sense organs that know a mate by touch, and the muscles they end in. Between the two is
    // his own connectome (Cook et al. 2019); nothing here says what to do next, nor which worm is a hermaphrodite.
    //   Senses: each of the nine pairs of rays holds two neurons. The B type opens to the outside and carries the
    //   polycystins LOV-1 and PKD-2 (Barr et al. 2001), without which a male does not answer a hermaphrodite (Barr &
    //   Sternberg 1999); it is driven by the cue on the cuticle under the fan, which adult hermaphrodites carry and males
    //   hardly do. The A type is driven by
    //   pressure: a fan that only brushes a body presses lightly, one held to a living body presses on its firm wall, and
    //   that keeps the answer going once the cuticle has started it (Weng et al. 2023). The hook and the postcloacal
    //   sensilla feel the lips of a vulva, which only a hermaphrodite has.
    //   Muscles: PVX and PVY, the interneurons that order him backward when the rays are touched (Sherlekar et al. 2013),
    //   are read together with the shared command cells. The hook and postcloacal neurons are the brake: without them a
    //   male backs past the vulva and does not stop there (Liu & Sternberg 1995). The protractor muscles push out the
    //   spicules.
    // The rest is mechanics: a fan that is pressed to a body holds on to it and slides along it only as he crawls; the
    // hook catches on a vulva; the spicules go in where there is an opening and lock there.
    internal sealed class MaleTail : IMaleTail
    {
        private const float ReceptorCurrent = 40f;
        // The fan reaches this far beyond the body, mm.
        private const float FanReach = 0.045f;
        private const float Bend = 0.2f;
        private const float ContactSeconds = 0.35f;
        private const float TornApart = 0.2f;
        // Pressure on the A-type rays of a fan that only brushes a body, against one that is held to it.
        private const float Brushing = 0.1f;
        // Feeling of the vulva falls off with distance along her body; its lips and the stretch of his tail that carries
        // the hook and the postcloacal sensilla are some tens of micrometres long.
        private const float VulvaReach = 0.05f;
        // How much of the backing interneurons' activity counts as an order to the ventral cord, over what they show
        // without a mate (their noise averaged over a third of a second stays below it).
        private const float BackingShare = 0.8f;
        private const float BackingRest = 0.025f;
        private const float OrderSeconds = 0.3f;
        // Activity of the muscles that curl the tail ventrally (the diagonal and the posterior ventral body-wall muscles) at
        // which the fan is pressed to the body it touches, and below which a pressed fan lets go.
        private const float PressOnset = 0.035f;
        private const float PressRelease = 0.025f;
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
        private const float HoldSpeed = 1.2f;

        private readonly INeuralNetwork _network;
        private readonly int[] _raysA, _raysB, _rays, _hook, _postcloacal, _spiculeSense, _backing, _protractor, _press;
        private readonly float _gain;
        private IReadOnlyList<IWormBody> _worms;
        private IWormBody _self;
        // The body under the fan, and her, when it is a hermaphrodite's.
        private IWormBody _touched;
        private IMate _mate;
        private float _contact, _cue, _atVulva, _refractory, _joined, _contraction, _order;
        private bool _pressed, _delivered;
        private Vector3 _on, _axis;
        private float _along, _bodyRadius;

        public MaleTail(INeuralNetwork network, float gain)
        {
            _network = network;
            _gain = gain;
            var c = network.Connectome;
            _rays = CellGroups.OrEmpty(c, "mate.rays");
            _raysA = OfType(c, _rays, 'A');
            _raysB = OfType(c, _rays, 'B');
            _hook = CellGroups.OrEmpty(c, "mate.hook");
            _postcloacal = CellGroups.OrEmpty(c, "mate.postcloacal");
            _spiculeSense = CellGroups.OrEmpty(c, "mate.spicule");
            _backing = CellGroups.OrEmpty(c, "mate.backing");
            _protractor = CellGroups.OrEmpty(c, "mate.protractor");
            _press = CellGroups.OrEmpty(c, "mate.press");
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

        public float Contact => _contact;

        public float Cue => _cue;

        public float Stillness { get; private set; }

        public IReadOnlyList<int> Rays => _rays;

        public IReadOnlyList<int> Hook => _hook;

        public IReadOnlyList<int> Postcloacal => _postcloacal;

        public IReadOnlyList<int> Protractor => _protractor;

        public void Meet(IReadOnlyList<IWormBody> worms, IWormBody self)
        {
            _worms = worms;
            _self = self;
        }

        public void Sense(Vector3 tail, float radius, float dt)
        {
            var fade = Mathf.Exp(-dt / ContactSeconds);
            _contact *= fade;
            _cue *= fade;
            _atVulva *= fade;
            _refractory = Mathf.Max(0f, _refractory - dt);
            // A body taken out of the tank is not felt any more, and a mating with it is over.
            if (_touched != null && !InTank(_touched))
            {
                Part();
                _touched = null;
                _mate = null;
            }

            var gap = Inserted ? Measure(_mate, tail) : Nearest(tail);
            if (gap - radius < FanReach)
            {
                _contact = 1f;
                _cue = Mathf.Max(_cue, _touched.CuticleCue);
                var off = (_along - 0.5f) * _touched.Length / VulvaReach;
                if (_mate != null) _atVulva = Mathf.Max(_atVulva, Mathf.Exp(-off * off));
            }

            var ready = _gain * Readiness;
            CellGroups.Drive(_network, _raysB, ready * ReceptorCurrent * _cue);
            CellGroups.Drive(_network, _raysA, ready * ReceptorCurrent * _contact * (_pressed || Inserted ? 1f : Brushing));
            CellGroups.Drive(_network, _hook, ready * ReceptorCurrent * _atVulva);
            CellGroups.Drive(_network, _postcloacal, ready * ReceptorCurrent * _atVulva);
            CellGroups.Drive(_network, _spiculeSense, ready * ReceptorCurrent * 0.5f * Protraction);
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

            // Only a vulva takes the spicules in.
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

        // Keeps a tail that is pressed to a body on it, beside it, and leaves it free to slide along it; with the spicules
        // in, it is held at the vulva. The rest of him is drawn after the tail: when she crawls, she tows him.
        public void Hold(Vector3[] nodes, float radius, float dt)
        {
            var press = CellGroups.MeanActivity(_network, _press);
            _pressed = _touched != null && _contact > 0.4f && press > (_pressed ? PressRelease : PressOnset);
            if (!_pressed && !Inserted) return;
            var last = nodes.Length - 1;
            Measure(_touched, nodes[last]);
            // Where he has stopped at the vulva, the hook catches on its lips and draws the tail onto it.
            var middle = _touched.Nodes[_touched.Nodes.Count / 2];
            var target = Inserted ? middle : Vector3.Lerp(_on, middle, Stillness / StillestStop * Mathf.Clamp01(_atVulva * 2f));
            var beside = Vector3.ProjectOnPlane(nodes[last] - target, _axis);
            beside.y = 0f;
            beside = beside.sqrMagnitude > 1e-10f ? beside.normalized : Vector3.Cross(Vector3.up, _axis).normalized;
            target += beside * (_bodyRadius + radius * 0.7f);
            var pull = target - nodes[last];
            pull.y = 0f;
            pull = Vector3.ClampMagnitude(pull, HoldSpeed * dt);
            for (var i = 0; i <= last; i++) nodes[i] += pull;
        }

        public string Describe(string otherwise)
        {
            if (Inserted) return "Mating";
            if (Readiness < 0.5f || _touched == null || _contact <= 0.5f) return otherwise;
            if (_atVulva > 0.4f) return Protraction > 0.2f ? "At the vulva, spicules out" : "At the vulva";
            if (_mate != null) return Backing > 0.02f ? "Backing along a hermaphrodite" : "Tail on a hermaphrodite";
            return Backing > 0.02f ? "Backing along a male" : "Tail on a male";
        }

        // The spicules come out of her as they part.
        private void Part()
        {
            if (!Inserted) return;
            if (_delivered) _refractory = RefractorySeconds;
            Inserted = false;
            Protraction = 0f;
        }

        // The body nearest to the tail, made the one under the fan; returns how far the tail is from its surface, mm.
        private float Nearest(Vector3 tail)
        {
            var best = float.MaxValue;
            IWormBody nearest = null;
            if (_worms != null)
            {
                for (var i = 0; i < _worms.Count; i++)
                {
                    var body = _worms[i];
                    if (body == _self) continue;
                    var span = body.Length * 0.6f + 0.2f;
                    if ((body.Position - tail).sqrMagnitude > span * span) continue;
                    var gap = Gap(body, tail, out _, out _, out _, out _);
                    if (gap >= best) continue;
                    best = gap;
                    nearest = body;
                }
            }

            if (nearest == null) return float.MaxValue;
            if (nearest != _touched)
            {
                _touched = nearest;
                _mate = nearest as IMate;
            }

            return Measure(nearest, tail);
        }

        // Where on a body a point is nearest, kept for the holding and the vulva; returns how far it is from the surface, mm.
        private float Measure(IWormBody body, Vector3 from) => body == null ? float.MaxValue : Gap(body, from, out _on, out _axis, out _along, out _bodyRadius);

        // Distance from a point to the surface of a body, with the point of its axis nearest to it.
        private static float Gap(IWormBody body, Vector3 from, out Vector3 on, out Vector3 axis, out float along, out float bodyRadius)
        {
            var nodes = body.Nodes;
            var radii = body.Radii;
            var last = nodes.Count - 1;
            var best = float.MaxValue;
            on = nodes[0];
            axis = Vector3.forward;
            along = 0f;
            bodyRadius = radii[0];
            for (var i = 0; i < last; i++)
            {
                var ab = nodes[i + 1] - nodes[i];
                var t = Mathf.Clamp01(Vector3.Dot(from - nodes[i], ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                var point = nodes[i] + ab * t;
                var r = Mathf.Lerp(radii[i], radii[i + 1], t);
                var d = Apart(from - point) - r;
                if (d >= best) continue;
                best = d;
                on = point;
                axis = ab.sqrMagnitude > 1e-10f ? ab.normalized : Vector3.forward;
                along = (i + t) / last;
                bodyRadius = r;
            }

            return best;
        }

        // How far the tail has to reach. On rough ground the two lie at different heights, and a tail bends up and down to
        // a body more easily than it stretches.
        private static float Apart(Vector3 offset)
        {
            offset.y *= Bend;
            return offset.magnitude;
        }

        private bool InTank(IWormBody body)
        {
            if (_worms == null) return false;
            for (var i = 0; i < _worms.Count; i++) if (_worms[i] == body) return true;
            return false;
        }

        private static int[] OfType(IConnectome connectome, int[] rays, char type)
        {
            var names = connectome.Cells.Names;
            var cells = new List<int>();
            foreach (var cell in rays)
            {
                var name = names[cell];
                if (name.Length > 2 && name[2] == type) cells.Add(cell);
            }

            return cells.ToArray();
        }
    }
}
