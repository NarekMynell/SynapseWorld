using System.Collections.Generic;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Moves all the worms of the tank together, so that bodies that touch settle against each other within the step:
    // none of them passes through another. Flanks that meet push each other aside. An end of a body that runs into
    // another body and goes on pushing slips over it, as worms do on a wet surface, and from then on that body lies
    // across the other where they overlap. Nothing here tells a male which of the worms is a hermaphrodite: he is shown
    // the bodies, and what his tail feels of them is up to his sense organs.
    internal sealed class WormMechanics : ISimulationStep
    {
        private const int Last = WormAnatomy.Segments;
        private const int NodeCount = WormAnatomy.Nodes;
        private const float Substep = 1f / 120f;
        private const int MostSubsteps = 8;
        // Parts of one body nearer to each other along it than this many joints cannot touch.
        private const int OwnGap = 6;
        // A body is looked at for touching itself only when it is curled this tight, as a share of its length between
        // its ends or between an end and its middle.
        private const float Curled = 0.3f;
        private const float ApartSeconds = 0.5f;

        private readonly IOrganismPopulation _population;
        private readonly List<IWormMechanic> _worms = new List<IWormMechanic>();
        private readonly List<IWormBody> _bodies = new List<IWormBody>();
        private readonly List<Crossing> _crossings = new List<Crossing>();
        private float _pending;

        public WormMechanics(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Mechanics;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            _worms.Clear();
            _bodies.Clear();
            for (var i = 0; i < members.Count; i++)
            {
                if (!(members[i].Model is IWormMechanic worm)) continue;
                _worms.Add(worm);
                _bodies.Add(worm);
            }

            for (var i = 0; i < members.Count; i++)
                if (members[i].Model is ISuitor suitor) suitor.Meet(_bodies);
            for (var c = _crossings.Count - 1; c >= 0; c--)
                if (!_worms.Contains(_crossings[c].Upper) || !_worms.Contains(_crossings[c].Lower)) _crossings.RemoveAt(c);

            if (seconds > 0f)
            {
                _pending += seconds;
                var steps = 0;
                for (; _pending >= Substep && steps < MostSubsteps; steps++, _pending -= Substep) Step(Substep);
                if (_pending >= Substep) _pending = 0f;
            }

            for (var i = 0; i < _worms.Count; i++) _worms[i].Ground(seconds);
            Stack(seconds);
            for (var i = 0; i < _worms.Count; i++) _worms[i].Settle(seconds);
        }

        private void Step(float dt)
        {
            for (var i = 0; i < _worms.Count; i++) _worms[i].Brace(dt);
            for (var i = 0; i < _worms.Count; i++) _worms[i].Couple(dt);
            for (var i = 0; i < _worms.Count; i++)
            {
                var a = _worms[i];
                TouchItself(a.Frame);
                for (var j = i + 1; j < _worms.Count; j++)
                {
                    var b = _worms[j];
                    if (!Near(a.Frame, b.Frame)) continue;
                    var crossing = Find(a, b);
                    Touch(a, b, crossing >= 0 && _crossings[crossing].Upper == a, crossing >= 0);
                    Touch(b, a, crossing >= 0 && _crossings[crossing].Upper == b, crossing >= 0);
                }
            }

            for (var i = 0; i < _worms.Count; i++) _worms[i].Move(dt);
        }

        // The nodes of one body against the stretches of another. Each of the two passes of a pair carries half of the
        // stiffness, since most contacts are found by both, and each body gives way by half of the overlap, so that
        // together they part by all of it and no more.
        private void Touch(IWormMechanic a, IWormMechanic b, bool rides, bool crossed)
        {
            var mine = a.Frame;
            var other = b.Frame;
            var nodes = mine.Nodes;
            var radii = mine.Radii;
            var stiffness = WormContact.Stiffness * 0.5f;
            for (var i = 0; i < NodeCount; i++)
            {
                var clings = a.Clings(i);
                // Where one lies across the other they are stacked, not side by side; only a part that holds on stays beside.
                if (crossed && !clings) continue;
                if (!Closest(other.Nodes, other.Radii, 0, Last, nodes[i], out var segment, out var along, out var nx, out var nz, out var distance, out var radius)) continue;
                var depth = radii[i] + radius - distance;
                if (depth <= 0f) continue;
                mine.Press(i, nx, nz, depth * 0.5f, stiffness);
                other.Press(segment, -nx, -nz, depth * 0.5f, stiffness * (1f - along));
                other.Press(segment + 1, -nx, -nz, depth * 0.5f, stiffness * along);
                var push = depth * WormContact.Stiffness / WormContact.GiveWay;
                a.Feel(i, nx, nz, push);
                b.Feel(along < 0.5f ? segment : segment + 1, -nx, -nz, push);
                if (!crossed && !clings && push > 1f && (i <= 1 || i >= Last - 1))
                {
                    _crossings.Add(new Crossing(a, b));
                    return;
                }
            }
        }

        // A body curled onto itself: its parts do not pass through each other either.
        private static void TouchItself(IWormFrame frame)
        {
            var nodes = frame.Nodes;
            var tight = Curled * frame.Length;
            tight *= tight;
            if (LevelSquare(nodes[0], nodes[Last]) > tight && LevelSquare(nodes[0], nodes[Last / 2]) > tight && LevelSquare(nodes[Last / 2], nodes[Last]) > tight) return;
            var radii = frame.Radii;
            for (var i = 0; i < Last - OwnGap; i++)
            {
                if (!Closest(nodes, radii, i + OwnGap, Last, nodes[i], out var segment, out var along, out var nx, out var nz, out var distance, out var radius)) continue;
                var depth = radii[i] + radius - distance;
                if (depth <= 0f) continue;
                frame.Press(i, nx, nz, depth * 0.5f, WormContact.Stiffness);
                frame.Press(segment, -nx, -nz, depth * 0.5f, WormContact.Stiffness * (1f - along));
                frame.Press(segment + 1, -nx, -nz, depth * 0.5f, WormContact.Stiffness * along);
            }
        }

        // Where one body lies across another it rests on the other's back; they part again once they no longer overlap.
        private void Stack(float seconds)
        {
            for (var i = 0; i < _worms.Count; i++) System.Array.Clear(_worms[i].Frame.Lift, 0, NodeCount);
            for (var c = _crossings.Count - 1; c >= 0; c--)
            {
                var crossing = _crossings[c];
                var upper = crossing.Upper.Frame;
                var lower = crossing.Lower.Frame;
                var overlap = false;
                for (var i = 0; i < NodeCount; i++)
                {
                    var node = upper.Nodes[i];
                    if (!Closest(lower.Nodes, lower.Radii, 0, Last, node, out var segment, out var along, out _, out _, out var distance, out var radius)) continue;
                    var reach = upper.Radii[i] + radius;
                    if (distance >= reach) continue;
                    overlap = true;
                    if (crossing.Upper.Clings(i)) continue;
                    var back = Mathf.Lerp(lower.Nodes[segment].y, lower.Nodes[segment + 1].y, along) + Mathf.Sqrt(reach * reach - distance * distance) - upper.Radii[i];
                    var raised = back - upper.Support[i];
                    if (raised <= 0f) continue;
                    upper.Support[i] = back;
                    upper.Lift[i] = Mathf.Clamp01(raised / (2f * radius));
                }

                var apart = overlap ? 0f : crossing.Apart + seconds;
                if (apart > ApartSeconds) _crossings.RemoveAt(c);
                else _crossings[c] = new Crossing(crossing.Upper, crossing.Lower, apart);
            }
        }

        private int Find(IWormMechanic a, IWormMechanic b)
        {
            for (var c = 0; c < _crossings.Count; c++)
            {
                var crossing = _crossings[c];
                if ((crossing.Upper == a && crossing.Lower == b) || (crossing.Upper == b && crossing.Lower == a)) return c;
            }

            return -1;
        }

        private static bool Near(IWormFrame a, IWormFrame b)
        {
            var reach = 0.5f * (a.Length + b.Length) + 4f * WormAnatomy.BodyRadius;
            return LevelSquare(a.Centre, b.Centre) < reach * reach;
        }

        private static float LevelSquare(Vector3 a, Vector3 b) => (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);

        // The stretch of a body nearest to a point on the level, among those from one joint to another: which stretch,
        // how far along it, the level direction from it to the point, how far away, and how thick the body is there.
        private static bool Closest(Vector3[] nodes, float[] radii, int from, int to, Vector3 point, out int segment, out float along, out float nx, out float nz,
            out float distance, out float radius)
        {
            var best = float.MaxValue;
            segment = from;
            along = 0f;
            float bx = 0f, bz = 0f;
            for (var j = from; j < to; j++)
            {
                var ax = nodes[j].x;
                var az = nodes[j].z;
                var sx = nodes[j + 1].x - ax;
                var sz = nodes[j + 1].z - az;
                var t = Mathf.Clamp01(((point.x - ax) * sx + (point.z - az) * sz) / Mathf.Max(1e-12f, sx * sx + sz * sz));
                var dx = point.x - (ax + sx * t);
                var dz = point.z - (az + sz * t);
                var d = dx * dx + dz * dz;
                if (d >= best) continue;
                best = d;
                segment = j;
                along = t;
                bx = dx;
                bz = dz;
            }

            nx = nz = distance = radius = 0f;
            if (best == float.MaxValue) return false;
            distance = Mathf.Sqrt(best);
            radius = Mathf.Lerp(radii[segment], radii[segment + 1], along);
            if (distance > 1e-6f)
            {
                nx = bx / distance;
                nz = bz / distance;
                return true;
            }

            // On the centreline itself: out sideways.
            var wx = nodes[segment + 1].z - nodes[segment].z;
            var wz = nodes[segment].x - nodes[segment + 1].x;
            var width = Mathf.Sqrt(wx * wx + wz * wz);
            if (width < 1e-9f) return false;
            nx = wx / width;
            nz = wz / width;
            return true;
        }

        private readonly struct Crossing
        {
            public Crossing(IWormMechanic upper, IWormMechanic lower, float apart = 0f)
            {
                Upper = upper;
                Lower = lower;
                Apart = apart;
            }

            public IWormMechanic Upper { get; }

            public IWormMechanic Lower { get; }

            // How long they have not overlapped, s.
            public float Apart { get; }
        }
    }
}
