using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The ground under a worm and what stands on it: what the body lies on, and what is in its way.
    internal sealed class WormGround : IWormGround
    {
        private const int Last = WormAnatomy.Segments;
        private const int NodeCount = WormAnatomy.Nodes;
        private const float GroundRefreshSeconds = 0.1f;
        // A rise this steep within one body width is a wall, not a slope.
        private const float WallRise = 0.3f;
        // A surface turned this far from level stands in the way of the flank instead of carrying it.
        private const float FlankNormal = 0.55f;
        private const float TankMargin = 0.5f;
        // How far above a node the ground under it is looked for: a little more than the highest step the worm climbs,
        // so that it climbs onto what it can and stays under a leaf that hangs over it.
        private const float ClimbReach = WallRise + 0.1f;
        // A worm sinks in seawater, mm/s: a slender rod of its girth and of 1.074 g/cm3 (Reina et al. 2013) in 1.025.
        private const float SinkSpeed = 0.4f;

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
        private bool _looked;

        private readonly ISurface _surface;
        private readonly IHabitatLayout _layout;
        private readonly IMovingThings _things;
        private readonly IWormFrame _frame;
        private readonly IWormPosture _posture;
        private readonly Vector3[] _nodes;
        private readonly float[] _radii;

        public WormGround(ISurface surface, IHabitatLayout layout, IMovingThings things, IWormFrame frame, IWormPosture posture)
        {
            _surface = surface;
            _layout = layout;
            _things = things;
            _frame = frame;
            _posture = posture;
            _nodes = frame.Nodes;
            _radii = frame.Radii;
            for (var i = 0; i < NodeCount; i++) _ground[i] = _surface.Ground(_nodes[i] + Vector3.up * 2f, 4f);
            System.Array.Copy(_nodes, _clear, NodeCount);
            Support(0f);
        }

        public float Submerged { get; private set; }

        public void Brace(IWormBody feeler)
        {
            var interior = _layout.Interior;
            float left = interior.min.x + TankMargin, right = interior.max.x - TankMargin, near = interior.min.z + TankMargin, far = interior.max.z - TankMargin;
            for (var i = 0; i < NodeCount; i++)
            {
                var p = _nodes[i];
                if (p.x < left) Blocked(feeler, i, 1f, 0f, left - p.x);
                else if (p.x > right) Blocked(feeler, i, -1f, 0f, p.x - right);
                if (p.z < near) Blocked(feeler, i, 0f, 1f, near - p.z);
                else if (p.z > far) Blocked(feeler, i, 0f, -1f, p.z - far);
                if (!_walled[i]) continue;
                var depth = _wallAt[i] - (_wallX[i] * p.x + _wallZ[i] * p.z);
                if (depth > 0f) Blocked(feeler, i, _wallX[i], _wallZ[i], depth);
            }

            if (_bankEnd >= 0)
            {
                var p = _nodes[_bankEnd];
                var depth = _bankX * p.x + _bankZ * p.z - _bankAt;
                if (depth < 0f) Blocked(feeler, _bankEnd, _bankX, _bankZ, -depth);
            }

            if (_things.Colliders.Count > 0) MeetThings();
        }

        public void Survey(float seconds, bool forwards)
        {
            _groundTimer -= seconds;
            if (seconds > 0f && _groundTimer <= 0f)
            {
                _groundTimer = GroundRefreshSeconds;
                Look(forwards);
            }

            Support(seconds);
        }

        // The body lies on the ground; where that is under water it sinks to it, from no higher than just under the surface.
        private void Support(float seconds)
        {
            var support = _frame.Support;
            var level = _layout.WaterLevel;
            var under = 0;
            for (var i = 0; i < NodeCount; i++)
            {
                var ground = _ground[i];
                if (ground < level && _layout.IsInPool(_nodes[i].x, _nodes[i].z))
                {
                    ground = Mathf.Max(ground, Mathf.Min(support[i], level - 2f * _radii[i]) - SinkSpeed * seconds);
                    if (ground + _radii[i] < level) under++;
                }

                support[i] = ground;
            }

            Submerged = (float)under / NodeCount;
        }

        private void Blocked(IWormBody feeler, int node, float nx, float nz, float depth)
        {
            _frame.Press(node, nx, nz, depth, WormContact.Stiffness);
            feeler.Feel(node, nx, nz, depth * WormContact.Stiffness / WormContact.GiveWay);
        }

        // Looks, ten times a second, at what is under the body and beside it.
        private void Look(bool forwards)
        {
            // Where the animal was set down the way is taken to be free.
            if (!_looked)
            {
                _looked = true;
                System.Array.Copy(_nodes, _clear, NodeCount);
            }

            // The flanks of a crawling worm slide along a pebble or a twig; they do not climb over it sideways or pass
            // through it. A face found beside a node is kept until nothing is found there any more. It holds the node
            // where the body touches it and no further out: a slope the body lies on does not push it off.
            for (var i = 0; i < NodeCount; i++)
            {
                var node = _nodes[i];
                var girth = _radii[i] * WormContact.Girth;
                // From where the way was last free: on to where the node is heading, or, beside a face already found,
                // to the node and a little into the face, so that a body at rest against it still finds it.
                var from = _clear[i];
                var to = _walled[i] ? node - new Vector3(_wallX[i], 0f, _wallZ[i]) * (girth * 0.5f) : node + (node - from);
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
                        _clear[i] = reached;
                        continue;
                    }
                }

                _walled[i] = false;
                _clear[i] = node;
            }

            for (var i = 0; i < NodeCount; i++) _ground[i] = _surface.Ground(_nodes[i], ClimbReach);

            LookAhead(forwards);
        }

        // The worm climbs slopes but not walls: a bank in the way of its leading end stops that end there, and it feels
        // it, the nose when it crawls forward and the tail when it backs.
        private void LookAhead(bool forwards)
        {
            var lead = forwards ? 0 : Last;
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
            var bounds = new Bounds(_nodes[0], Vector3.zero);
            for (var i = 1; i < NodeCount; i++) bounds.Encapsulate(_nodes[i]);
            bounds.Expand(2f * WormAnatomy.BodyRadius);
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
