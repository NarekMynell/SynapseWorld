using System.Collections.Generic;
using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal sealed class FlyFeet : IFlyFeet
    {
        private const int Legs = FlyAnatomy.Legs;
        // Lengths are those of a fly of the size its anatomy was measured on.
        private const float StrideLength = 1.9f;
        private const float SwingFraction = 0.42f;
        private const float SwingHeight = 0.28f;
        // How far from its place a foot is left standing, mm: under a body that stands, and at most under one that walks.
        private const float StanceSlack = 0.45f;
        private const float StanceLimit = 1.7f;
        // How long a foot of a standing fly takes to a new place, s, and how many step at once.
        private const float StepSeconds = 0.08f;
        private const int StepsAtOnce = 3;
        // How fast the feet draw the body over the middle of what they hold and turn it lengthwise, s.
        private const float DrawSeconds = 0.15f;
        private const float AlignSeconds = 0.3f;

        // Where a foot looks for a hold, as shares of the way out to its place, sideways and lengthwise: at its place, then
        // closer in at its own level, then closer to the middle of the body, at last under it.
        private static readonly Vector2[] Holds =
        {
            new(1f, 1f), new(0.7f, 1f), new(0.45f, 1f), new(0.25f, 1f), new(0.1f, 1f),
            new(1f, 0.6f), new(0.5f, 0.6f), new(0.1f, 0.6f), new(1f, 0.2f), new(0.5f, 0.2f), new(0.1f, 0.2f), new(0f, 0f),
        };

        private readonly ISurface _surface;
        private readonly IFlyLegs _legs;
        private readonly Vector3[] _places = new Vector3[Legs];
        private readonly bool[] _swing = new bool[Legs];
        private readonly Vector3[] _swingFrom = new Vector3[Legs];
        private readonly Vector3[] _swingTo = new Vector3[Legs];
        // Which of the holds each foot found, or -1, and the way the surface faces there.
        private readonly int[] _hold = new int[Legs];
        private readonly Vector3[] _holdNormal = new Vector3[Legs];
        // How far each foot of a standing fly is on a step to a new place, 0 when it stands.
        private readonly float[] _step = new float[Legs];
        private float _gaitPhase;
        private Pose _planted;
        private bool _settled, _centred;

        public FlyFeet(ISurface surface, IFlyLegs legs)
        {
            _surface = surface;
            _legs = legs;
        }

        public IReadOnlyList<Vector3> Places => _places;

        public Pose Walk(Pose body, float speed, float turn, float dt)
        {
            var pivoting = Mathf.Abs(speed) < 2f;
            var frequency = Mathf.Max(Mathf.Abs(speed) / (StrideLength * _legs.Size), pivoting ? Mathf.Abs(turn) / 30f : 0f);
            frequency = Mathf.Clamp(frequency, 3f, 16f);
            _gaitPhase = (_gaitPhase + frequency * dt) % 1f;
            var velocity = body.forward * speed;
            var spin = body.up * (turn * Mathf.Deg2Rad);
            var lead = (1f - SwingFraction) / frequency * 0.5f;
            _settled = false;
            for (var leg = 0; leg < Legs; leg++)
            {
                var phase = (_gaitPhase + FlyAnatomy.GaitOffset(leg)) % 1f;
                var swinging = phase < SwingFraction;
                var rest = Rest(body, leg);
                if (_step[leg] > 0f)
                {
                    _step[leg] = 0f;
                    _swingTo[leg] = Foothold(body, leg, rest);
                    _swing[leg] = true;
                }

                if (swinging && !_swing[leg])
                {
                    _swingFrom[leg] = _places[leg];
                    var ahead = rest + (velocity + Vector3.Cross(spin, rest - body.position)) * (lead + SwingFraction / frequency);
                    _swingTo[leg] = Foothold(body, leg, ahead);
                }

                if (swinging) _places[leg] = Between(leg, _swingTo[leg], phase / SwingFraction, body.up * (SwingHeight * _legs.Size));
                else if (_swing[leg]) _places[leg] = _swingTo[leg];
                _swing[leg] = swinging;
                // A foot left far behind (a sudden turn, a climb onto a stone) is put down again rather than dragged.
                if (!swinging && (_places[leg] - rest).sqrMagnitude > StanceLimit * StanceLimit) _places[leg] = Foothold(body, leg, rest);
            }

            return Draw(body, false, dt);
        }

        public Pose Stand(Pose body, float dt)
        {
            // A fly that has not stirred since its feet came down has nothing to look for.
            var still = _settled && (body.position - _planted.position).sqrMagnitude < 1e-6f && Quaternion.Dot(body.rotation, _planted.rotation) > 0.9999995f;
            if (!still) Plant(body, dt);
            return Draw(body, true, dt);
        }

        public void SetDown(Pose body)
        {
            _settled = false;
            for (var leg = 0; leg < Legs; leg++)
            {
                _swing[leg] = false;
                _step[leg] = 0f;
                _places[leg] = Foothold(body, leg, Rest(body, leg));
            }
        }

        public void Hang(Pose body)
        {
            for (var leg = 0; leg < Legs; leg++) _places[leg] = body.position + body.rotation * (_legs.FootRest(leg) * 0.55f + new Vector3(0f, 0.2f, -0.15f) * _legs.Size);
        }

        public void Grip(Vector3[] holds)
        {
            _settled = false;
            for (var leg = 0; leg < Legs; leg++)
            {
                _swing[leg] = false;
                _step[leg] = 0f;
                _places[leg] = holds[leg];
            }
        }

        // The two halves of a blade face apart: on one, the fly goes by the mean of what is under its feet.
        public Vector3 Facing(Vector3 footing, Vector3 up)
        {
            if (!IsNarrow()) return footing;
            var mean = Vector3.zero;
            for (var leg = 0; leg < Legs; leg++) if (_hold[leg] >= 0 && Vector3.Dot(_holdNormal[leg], up) > 0.2f) mean += _holdNormal[leg];
            return mean.sqrMagnitude > 1e-4f ? mean.normalized : footing;
        }

        private Vector3 Rest(Pose body, int leg) => body.position + body.rotation * _legs.FootRest(leg);

        private Vector3 Between(int leg, Vector3 to, float share, Vector3 lift) => Vector3.Lerp(_swingFrom[leg], to, Mathf.SmoothStep(0f, 1f, share)) + lift * Mathf.Sin(share * Mathf.PI);

        private void Plant(Pose body, float dt)
        {
            var stepping = 0;
            for (var leg = 0; leg < Legs; leg++)
            {
                if (_swing[leg]) StepFrom(leg);
                _swing[leg] = false;
                if (_step[leg] > 0f) stepping++;
            }

            for (var leg = 0; leg < Legs; leg++)
            {
                var rest = Foothold(body, leg, Rest(body, leg));
                if (_step[leg] <= 0f)
                {
                    if (stepping >= StepsAtOnce || (_places[leg] - rest).sqrMagnitude < StanceSlack * StanceSlack) continue;
                    StepFrom(leg);
                    stepping++;
                }

                _step[leg] += dt / StepSeconds;
                if (_step[leg] >= 1f)
                {
                    _step[leg] = 0f;
                    _places[leg] = rest;
                    continue;
                }

                _places[leg] = Between(leg, rest, _step[leg], body.up * Mathf.Min(SwingHeight, 0.3f * Vector3.Distance(_swingFrom[leg], rest)));
            }

            _settled = stepping == 0;
            _centred = false;
            _planted = body;
        }

        private void StepFrom(int leg)
        {
            _swingFrom[leg] = _places[leg];
            _step[leg] = 1e-3f;
        }

        // On a blade or a stem narrower than its stance the feet draw a fly over the middle of what they hold and, when it
        // stands, turn it lengthwise and back from the tip. This is the pull of its legs, not a decision.
        private Pose Draw(Pose body, bool standing, float dt)
        {
            if (standing && _settled && _centred || !IsNarrow()) return body;
            var count = 0;
            float x = 0f, z = 0f, xx = 0f, zz = 0f, xz = 0f;
            var inverse = Quaternion.Inverse(body.rotation);
            for (var leg = 0; leg < Legs; leg++)
            {
                if (_hold[leg] < 0) continue;
                var foot = inverse * (_places[leg] - body.position);
                x += foot.x;
                z += foot.z;
                xx += foot.x * foot.x;
                zz += foot.z * foot.z;
                xz += foot.x * foot.z;
                count++;
            }

            if (count == 0) return body;
            x /= count;
            z /= count;
            xx = xx / count - x * x;
            zz = zz / count - z * z;
            xz = xz / count - x * z;
            // Feet set down all round give the body no direction to turn to.
            var turn = Mathf.Sqrt((zz - xx) * (zz - xx) + 4f * xz * xz) < 0.3f * (xx + zz) ? 0f : 0.5f * Mathf.Atan2(2f * xz, zz - xx) * Mathf.Rad2Deg;
            if (!standing) z = 0f;
            _centred = Mathf.Abs(x) < 0.02f && Mathf.Abs(z) < 0.2f && Mathf.Abs(turn) < 1f;
            if (standing && _centred) return body;
            var drawn = body.position + (body.right * x + body.forward * z) * (1f - Mathf.Exp(-dt / DrawSeconds));
            return new Pose(drawn, standing ? Quaternion.AngleAxis(turn * (1f - Mathf.Exp(-dt / AlignSeconds)), body.up) * body.rotation : body.rotation);
        }

        private bool IsNarrow()
        {
            for (var leg = 0; leg < Legs; leg++) if (_hold[leg] != 0) return true;
            return false;
        }

        // Where a foot comes down: on the surface at its place or, where that is past the edge of a leaf or a blade, at the
        // nearest hold further in, as a fly clasps a stem. With nothing in reach the leg is drawn up.
        private Vector3 Foothold(Pose body, int leg, Vector3 place)
        {
            var up = body.up;
            var hip = body.position + body.rotation * _legs.Hip(leg);
            var reach = _legs.Reach(leg);
            var way = Quaternion.Inverse(body.rotation) * (place - body.position);
            for (var i = 0; i < Holds.Length; i++)
            {
                var at = body.position + body.rotation * new Vector3(way.x * Holds[i].x, way.y, way.z * Holds[i].y);
                if (!_surface.Cast(at + up * 0.9f, -up, 2.4f, true, out var contact) || (contact.Point - hip).sqrMagnitude >= reach * reach) continue;
                _hold[leg] = i;
                _holdNormal[leg] = contact.Normal;
                return contact.Point;
            }

            _hold[leg] = -1;
            return Vector3.Lerp(place, hip, 0.4f);
        }
    }
}
