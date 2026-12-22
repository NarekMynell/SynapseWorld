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
    //   hardly do. The A type is driven by pressure: a fan that only brushes a body presses lightly, one held to a living
    //   body presses on its firm wall, and that keeps the answer going once the cuticle has started it (Weng et al.
    //   2023). The hook and the postcloacal sensilla feel the lips of a vulva, which only a hermaphrodite has, and only
    //   on her belly.
    //   Muscles: PVX and PVY, the interneurons that order him backward when the rays are touched (Sherlekar et al. 2013),
    //   are read together with the shared command cells. The diagonal muscles and the ventral body-wall muscles of the
    //   tail curl it toward its belly, which the tail turns to the body it touches; that presses the fan on her, and at
    //   her head or tail it carries the tail round the end to her other side (Liu & Sternberg 1995). The hook and
    //   postcloacal neurons are the brake: without them a male backs past the vulva and does not stop there. The
    //   protractor muscles push out the spicules.
    // The rest is mechanics: a fan pressed to a body holds on to it and slides along it as he crawls; the hook catches
    // on a vulva; the spicules go in where there is an opening and lock there, and then whoever crawls tows the other.
    internal sealed class MaleTail : IMaleTail
    {
        private const int Last = WormAnatomy.Segments;
        // The stretch of tail that carries the fan and its rays, and the joint just before the cloaca.
        private const int FanFrom = Last - 3;
        private const int Cloaca = Last - 1;
        private const float ReceptorCurrent = 40f;
        // The fan reaches this far beyond the body, mm.
        private const float FanReach = 0.045f;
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
        // which the fan is pressed to the body it touches, below which a pressed fan lets go, and at which the tail is
        // curled as tightly as it goes.
        private const float PressOnset = 0.035f;
        private const float PressRelease = 0.025f;
        private const float CurlFull = 0.105f;
        private const float CurlSeconds = 0.25f;
        // The tightest curl of the tail, radians per mm: round a body of the hermaphrodite's width. From where along the
        // body it begins.
        private const float CurlCurvature = 13f;
        private const float CurlFrom = 0.72f;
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
        // How firmly a pressed fan holds to a cuticle and inserted spicules hold in the vulva, in the units of
        // WormContact: the fan lets go under a pull that tows him sideways, the spicules do not.
        private const float FanHold = 1.5f;
        private const float SpiculeHold = 30f;

        private readonly INeuralNetwork _network;
        private readonly int[] _raysA, _raysB, _rays, _hook, _postcloacal, _spiculeSense, _backing, _protractor, _press;
        private readonly float _gain;
        private IReadOnlyList<IWormBody> _worms;
        private IWormBody _self;
        // The body under the fan, and her, when it is a hermaphrodite's.
        private IWormBody _touched;
        private IMate _mate;
        private float _contact, _cue, _atVulva, _refractory, _joined, _contraction, _order, _curl;
        private bool _pressed, _delivered, _onBelly;
        // Where along her body the cloaca is, and which way round the tail curls to reach her.
        private float _along, _towards = 1f;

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

        public bool Holds => _pressed || Inserted;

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

        public void Sense(IWormFrame own, float dt)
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
            }

            if (!Inserted) Find(own);
            // A larva under the fan may come of age there.
            _mate = _touched is IMate mate && mate.HasVulva ? mate : null;
            if (_touched != null && Gap(own, _touched.Frame) < FanReach)
            {
                _contact = 1f;
                _cue = Mathf.Max(_cue, _touched.CuticleCue);
                Locate(own, _touched);
                var off = (_along - WormAnatomy.Vulva) * _touched.Frame.Length / VulvaReach;
                if (_mate != null && _onBelly) _atVulva = Mathf.Max(_atVulva, Mathf.Exp(-off * off));
            }

            var ready = _gain * Readiness;
            CellGroups.Drive(_network, _raysB, ready * ReceptorCurrent * _cue);
            CellGroups.Drive(_network, _raysA, ready * ReceptorCurrent * _contact * (Holds ? 1f : Brushing));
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

            var press = CellGroups.MeanActivity(_network, _press);
            _pressed = _touched != null && _contact > 0.4f && press > (_pressed ? PressRelease : PressOnset);
            var curl = Inserted ? 1f : _pressed ? Mathf.InverseLerp(PressRelease, CurlFull, press) : 0f;
            _curl = Mathf.Lerp(_curl, curl, 1f - Mathf.Exp(-dt / CurlSeconds));

            // Only a vulva takes the spicules in, and only from the side it opens to.
            var close = _mate != null && _onBelly && _contact > 0.5f && Mathf.Abs(_along - WormAnatomy.Vulva) * _mate.Frame.Length < EntryDistance;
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

        // The curl of the tail toward the body it is pressed to.
        public void Bend(float[] rest, float spacing)
        {
            if (_curl <= 0.001f) return;
            var first = Mathf.CeilToInt(CurlFrom * Last);
            for (var joint = first; joint < Last; joint++)
            {
                var share = Mathf.Clamp01((joint - first + 1f) / 3f);
                rest[joint] += _towards * _curl * share * CurlCurvature * spacing;
            }
        }

        // A fan that is pressed to a body holds on to it and is free to slide along it; where he has stopped at the vulva
        // the hook catches on its lips and draws the cloaca onto it, and with the spicules in it is held there.
        public void Couple(IWormFrame own)
        {
            if (!Holds || _touched == null) return;
            var other = _touched.Frame;
            if (!Inserted)
            {
                for (var i = FanFrom; i <= Last; i++)
                {
                    var distance = other.Nearest(own.Nodes[i], out var segment, out var along, out var on, out var radius);
                    var gap = distance - radius - own.Radii[i];
                    if (gap <= 0f || gap > FanReach || distance < 1e-6f) continue;
                    var nx = (own.Nodes[i].x - on.x) / distance;
                    var nz = (own.Nodes[i].z - on.z) / distance;
                    // Each of the two comes half of the way.
                    var half = gap * 0.5f;
                    own.Press(i, -nx, -nz, half, FanHold);
                    other.Press(segment, nx, nz, half, FanHold * (1f - along));
                    other.Press(segment + 1, nx, nz, half, FanHold * along);
                }
            }

            if (_mate == null) return;
            var hold = Inserted ? SpiculeHold : FanHold * Stillness / StillestStop * Mathf.Clamp01(_atVulva * 2f);
            if (hold <= 0f) return;
            _mate.VulvaAt(out var opening, out var outward, out var middle);
            var seat = opening + outward * own.Radii[Cloaca];
            var x = 0.5f * (seat.x - own.Nodes[Cloaca].x);
            var z = 0.5f * (seat.z - own.Nodes[Cloaca].z);
            own.Draw(Cloaca, x, z, hold);
            other.Draw(middle, -x, -z, hold * 0.5f);
            other.Draw(middle + 1, -x, -z, hold * 0.5f);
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

        // The body nearest to the fan becomes the one under it.
        private void Find(IWormFrame own)
        {
            if (_worms == null) return;
            var best = float.MaxValue;
            IWormBody nearest = null;
            var tail = own.Nodes[Last];
            for (var i = 0; i < _worms.Count; i++)
            {
                var body = _worms[i];
                if (body == _self) continue;
                var frame = body.Frame;
                var span = frame.Length * 0.6f + 0.2f;
                if ((frame.Centre - tail).sqrMagnitude > span * span) continue;
                var gap = Gap(own, frame);
                if (gap >= best) continue;
                best = gap;
                nearest = body;
            }

            _touched = nearest;
        }

        // How far the fan is from the surface of a body, mm.
        private static float Gap(IWormFrame own, IWormFrame other)
        {
            var gap = float.MaxValue;
            for (var i = FanFrom; i <= Last; i++)
                gap = Mathf.Min(gap, other.Nearest(own.Nodes[i], out _, out _, out _, out var radius) - radius - own.Radii[i]);
            return gap;
        }

        // Where on the body the cloaca lies: how far along it, whether on its belly, and which way the tail has to curl
        // to press on it. The tail turns its own belly, where the fan opens, to the body it touches.
        private void Locate(IWormFrame own, IWormBody body)
        {
            var other = body.Frame;
            var cloaca = own.Nodes[Cloaca];
            other.Nearest(cloaca, out var segment, out var along, out var on, out _);
            _along = (segment + along) / Last;
            var way = other.Nodes[segment + 1] - other.Nodes[segment];
            _onBelly = Left(way, cloaca - on) * body.Belly > 0f;
            _towards = Left(own.Nodes[Last] - own.Nodes[FanFrom], on - cloaca) >= 0f ? 1f : -1f;
        }

        // Positive when a level offset lies to the left of a level direction, seen from above.
        private static float Left(Vector3 direction, Vector3 offset) => direction.x * offset.z - direction.z * offset.x;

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
