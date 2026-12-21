using System;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The worm on the ground: what it lies on, what stands in its way, and its turn in the step that moves all worms.
    internal abstract partial class WormModel
    {
        private const float GroundRefreshSeconds = 0.1f;
        // A rise this steep within one body width is a wall, not a slope.
        private const float WallRise = 0.3f;
        // A surface turned this far from level stands in the way of the flank instead of carrying it.
        private const float FlankNormal = 0.55f;
        private const float TankMargin = 0.5f;
        private const float SpeedSeconds = 0.3f;

        private readonly float[] _ground = new float[NodeCount];
        // Where each node was when the way was last known to be free, and the face of whatever stands beside it now.
        private readonly Vector3[] _clear = new Vector3[NodeCount];
        private readonly bool[] _walled = new bool[NodeCount];
        private readonly float[] _wallX = new float[NodeCount];
        private readonly float[] _wallZ = new float[NodeCount];
        private readonly float[] _wallAt = new float[NodeCount];
        // A bank too steep to climb in front of the leading end.
        private int _bankEnd = -1;
        private float _bankX, _bankZ, _bankAt;
        private float _groundTimer;
        private Vector3 _middle;

        public void Brace(float dt)
        {
            _motion.ClearLoads();
            var swim = _layout.IsSubmerged(_nodes[0]) ? 1f : Mathf.Clamp01((_wetness - 0.9f) * 10f);
            _posture.SetMedium(Mathf.Lerp(GroundDrag, WaterDrag, swim), Mathf.Lerp(GroundRatio, WaterRatio, swim));

            var interior = _layout.Interior;
            float left = interior.min.x + TankMargin, right = interior.max.x - TankMargin, near = interior.min.z + TankMargin, far = interior.max.z - TankMargin;
            for (var i = 0; i < NodeCount; i++)
            {
                var p = _nodes[i];
                if (p.x < left) Blocked(i, 1f, 0f, left - p.x);
                else if (p.x > right) Blocked(i, -1f, 0f, p.x - right);
                if (p.z < near) Blocked(i, 0f, 1f, near - p.z);
                else if (p.z > far) Blocked(i, 0f, -1f, p.z - far);
                if (!_walled[i]) continue;
                var depth = _wallAt[i] - (_wallX[i] * p.x + _wallZ[i] * p.z);
                if (depth > 0f) Blocked(i, _wallX[i], _wallZ[i], depth);
            }

            if (_bankEnd >= 0)
            {
                var p = _nodes[_bankEnd];
                var depth = _bankX * p.x + _bankZ * p.z - _bankAt;
                if (depth < 0f) Blocked(_bankEnd, _bankX, _bankZ, -depth);
            }

            if (_things.Colliders.Count > 0) MeetThings();
        }

        public void Couple(float dt) => CoupleMore(dt);

        public void Move(float dt) => _motion.Step(dt);

        public void Ground(float seconds)
        {
            _groundTimer -= seconds;
            if (seconds > 0f && _groundTimer <= 0f)
            {
                _groundTimer = GroundRefreshSeconds;
                Survey();
            }

            var support = _frame.Support;
            var water = _layout.WaterLevel - 0.02f;
            for (var i = 0; i < NodeCount; i++)
                support[i] = _layout.IsInPool(_nodes[i].x, _nodes[i].z) ? Mathf.Max(_ground[i], water) : _ground[i];
        }

        public void Settle(float seconds)
        {
            _motion.Settle(seconds);
            var middle = Vector3.zero;
            for (var i = 0; i < NodeCount; i++) middle += _nodes[i];
            middle /= NodeCount;
            if (seconds > 0f) _speed = Mathf.Lerp(_speed, Vector3.Distance(_middle, middle) / seconds, 1f - Mathf.Exp(-seconds / SpeedSeconds));
            _middle = middle;
        }

        private void LayDown()
        {
            for (var i = 0; i < NodeCount; i++) _ground[i] = _surface.Ground(_nodes[i] + Vector3.up * 2f, 4f);
            Ground(0f);
            Settle(0f);
            Array.Copy(_nodes, _clear, NodeCount);
        }

        private void Blocked(int node, float nx, float nz, float depth)
        {
            _frame.Press(node, nx, nz, depth, WormContact.Stiffness);
            Feel(node, nx, nz, depth * WormContact.Stiffness / WormContact.GiveWay);
        }

        // Looks, ten times a second, at what is under the body and beside it.
        private void Survey()
        {
            for (var i = 0; i < NodeCount; i++) _ground[i] = _surface.Ground(_nodes[i], 1.2f);

            // The flanks of a crawling worm slide along a pebble or a twig; they do not climb over it sideways or pass
            // through it. A face found beside a node is kept until nothing is found there any more. It holds the node
            // where the body touches it and no further out: a slope the body lies on does not push it off.
            for (var i = 0; i < NodeCount; i++)
            {
                var node = _nodes[i];
                var girth = _radii[i] * WormContact.Girth;
                Vector3 from, to;
                if (_walled[i])
                {
                    var normal = new Vector3(_wallX[i], 0f, _wallZ[i]);
                    from = node + normal * (girth * 2f);
                    to = node - normal * girth;
                }
                else
                {
                    from = _clear[i];
                    to = node + (node - from);
                }

                if (_surface.Sweep(from, to, girth, out var reached, out var contact) && contact.Normal.y < FlankNormal)
                {
                    var nx = contact.Normal.x;
                    var nz = contact.Normal.z;
                    var level = Mathf.Sqrt(nx * nx + nz * nz);
                    if (level > 1e-4f)
                    {
                        _walled[i] = true;
                        _wallX[i] = nx / level;
                        _wallZ[i] = nz / level;
                        _wallAt[i] = _wallX[i] * reached.x + _wallZ[i] * reached.z;
                    }
                }
                else
                {
                    _walled[i] = false;
                }

                if (!_walled[i] || _wallX[i] * node.x + _wallZ[i] * node.z >= _wallAt[i]) _clear[i] = node;
            }

            LookAhead();
        }

        // The worm climbs slopes but not walls: a bank in the way of its leading end stops that end there, and it feels
        // it, the nose when it crawls forward and the tail when it backs.
        private void LookAhead()
        {
            var lead = _direction > 0f ? 0 : Last;
            var way = lead == 0 ? _posture.AxisAt(0) : -_posture.AxisAt(Last);
            var end = _nodes[lead];
            var ahead = end + way * (WormAnatomy.BodyRadius * 2f);
            var rise = _surface.Ground(ahead, 1.2f) - (end.y - _radii[lead]);
            if (rise < WallRise)
            {
                _bankEnd = -1;
                return;
            }

            // A bank already found is kept where it was while the end still faces it.
            if (_bankEnd == lead && -(way.x * _bankX + way.z * _bankZ) > 0.7f) return;
            _bankEnd = lead;
            _bankX = -way.x;
            _bankZ = -way.z;
            _bankAt = _bankX * end.x + _bankZ * end.z;
        }

        // A stone that rolls into the worm or is set down on it pushes the body aside.
        private void MeetThings()
        {
            var things = _things.Colliders;
            var bounds = Bounds;
            for (var t = 0; t < things.Count; t++)
            {
                var thing = things[t];
                if (thing == null || !thing.bounds.Intersects(bounds)) continue;
                for (var i = 0; i < NodeCount; i++)
                {
                    var away = _nodes[i] - thing.ClosestPoint(_nodes[i]);
                    var gap = away.magnitude;
                    if (gap >= _radii[i]) continue;
                    // From above there is no way out but to the side, away from the middle of the thing.
                    if (away.x * away.x + away.z * away.z < 1e-8f) away = _nodes[i] - thing.bounds.center;
                    var level = Mathf.Sqrt(away.x * away.x + away.z * away.z);
                    if (level < 1e-5f) continue;
                    _frame.Press(i, away.x / level, away.z / level, _radii[i] - gap, WormContact.Stiffness);
                }
            }
        }
    }
}
