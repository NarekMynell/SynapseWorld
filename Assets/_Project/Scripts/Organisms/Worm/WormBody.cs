using System;
using Unity.IL2CPP.CompilerServices;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The body as it lies on the ground: a centreline of joints that cannot stretch, bent by its muscles in a medium that
    // resists sideways motion far more than sliding along (resistive force theory; Cn/Ct about 40 on wet agar or soil,
    // 1.5 in water). At this scale nothing has inertia: at every step the drag on the whole body balances the pull of
    // each joint toward the bend its muscles ask for and whatever presses on the body from outside. The unknowns are the
    // place and heading of the head and the joint angles, so the length is kept exactly; joint stiffness and contact
    // stiffness are taken implicitly, so the step is stable however stiff they are. Crawling comes out of this as the
    // force-free motion of a body whose bends travel, and so does being stopped, pushed aside or bent by what it meets.
    internal sealed class WormBody : IWormFrame, IWormPosture, IWormMotion, IWormGrowth
    {
        public const int Segments = WormAnatomy.Segments;
        public const int NodeCount = Segments + 1;
        private const int Unknowns = Segments + 2;
        // A tube cannot fold tighter than about its own width.
        private const float SharpestJoint = 0.75f;
        private const float Gravity = 9810f;
        private const float FallGap = 0.3f;
        private const float SettleSeconds = 0.04f;
        // How steeply the body can lie, as rise over its own length. The rest of the length lies along the ground, so the
        // animal is as long on a slope as on the flat.
        private const float SteepestLie = 0.85f;
        // Drag on a stretch of body that lies on another body instead of on the ground, against the ground's.
        private const float RidingDrag = 0.25f;
        // Unevenness under the body smaller than this share of the distance between two joints is pressed into or
        // bridged by the soft body and does not draw its joints together along the ground.
        private const float Unevenness = 0.35f;

        private readonly Vector3[] _nodes = new Vector3[NodeCount];
        private readonly float[] _radii;
        private readonly float[] _joint = new float[NodeCount];
        private readonly float[] _rest = new float[NodeCount];
        private readonly float[] _firmness = new float[NodeCount];
        private readonly float[] _run = new float[Segments];
        private readonly float[] _lie = new float[NodeCount];
        private readonly float[] _support = new float[NodeCount];
        private readonly float[] _lift = new float[NodeCount];
        private readonly float[] _forceX = new float[NodeCount];
        private readonly float[] _forceZ = new float[NodeCount];
        private readonly float[] _holdXX = new float[NodeCount];
        private readonly float[] _holdXZ = new float[NodeCount];
        private readonly float[] _holdZZ = new float[NodeCount];
        private readonly double[] _x = new double[NodeCount];
        private readonly double[] _z = new double[NodeCount];
        private readonly double[] _sxx = new double[NodeCount + 1];
        private readonly double[] _sxz = new double[NodeCount + 1];
        private readonly double[] _szz = new double[NodeCount + 1];
        private readonly double[] _sux = new double[NodeCount + 1];
        private readonly double[] _suz = new double[NodeCount + 1];
        private readonly double[] _s2 = new double[NodeCount + 1];
        private readonly double[] _sfx = new double[NodeCount + 1];
        private readonly double[] _sfz = new double[NodeCount + 1];
        private readonly double[] _st = new double[NodeCount + 1];
        private readonly double[] _matrix = new double[Unknowns * Unknowns];
        private readonly double[] _right = new double[Unknowns];
        private float _spacing;
        private float _heading;
        private float _dragNormal = 1f;
        private float _dragTangent = 1f / 40f;
        private float _fallSpeed;

        public WormBody(float length, float[] radii, Vector3 head, Vector3 forward)
        {
            if (radii == null || radii.Length != NodeCount) throw new ArgumentException("one radius for each node", nameof(radii));
            Length = length;
            _radii = radii;
            _spacing = length / Segments;
            _heading = Mathf.Atan2(-forward.z, -forward.x);
            _nodes[0] = head;
            for (var i = 0; i < Segments; i++) _run[i] = _spacing;
            for (var i = 0; i < NodeCount; i++) _support[i] = head.y - radii[i];
            Rebuild();
            for (var i = 0; i < NodeCount; i++) _nodes[i].y = head.y;
        }

        public float Length { get; private set; }

        // Length of body between two neighbouring nodes, mm.
        public float Spacing => _spacing;

        public Vector3[] Nodes => _nodes;

        public float[] Radii => _radii;

        // Bend the muscles ask of each joint, radians, and how hard they pull toward it. Written by the owner.
        public float[] Rest => _rest;

        public float[] Firmness => _firmness;

        // How far each node is raised onto another body, 0..1.
        public float[] Lift => _lift;

        public Vector3 Centre => _nodes[Segments / 2];

        public Vector3 Heading
        {
            get
            {
                var ahead = _nodes[0] - _nodes[2];
                ahead.y = 0f;
                return ahead.sqrMagnitude > 1e-10f ? ahead.normalized : Vector3.forward;
            }
        }

        // Bend of the body at a node, radians per mm; positive turns left on the way to the tail, seen from above.
        public float Curvature(int node) => node <= 0 || node >= Segments ? 0f : _joint[node] / _spacing;

        // Level direction of the body at a node, toward the head.
        public Vector3 AxisAt(int node)
        {
            var axis = _nodes[Mathf.Max(0, node - 1)] - _nodes[Mathf.Min(Segments, node + 1)];
            axis.y = 0f;
            return axis.sqrMagnitude > 1e-10f ? axis.normalized : Vector3.forward;
        }

        // The joints keep their bends, and the longer body is laid out from the head.
        public void Resize(float length, float girdle)
        {
            var growth = length / Length;
            Length = length;
            _spacing = length / Segments;
            WormAnatomy.Shape(_radii, girdle);
            for (var i = 0; i < Segments; i++) _run[i] *= growth;
            Rebuild();
        }

        // Drag across the body for each millimetre of it, and how many times less it is along the body.
        public void SetMedium(float dragNormal, float ratio)
        {
            _dragNormal = dragNormal;
            _dragTangent = dragNormal / Mathf.Max(1f, ratio);
        }

        public void ClearLoads()
        {
            Array.Clear(_forceX, 0, NodeCount);
            Array.Clear(_forceZ, 0, NodeCount);
            Array.Clear(_holdXX, 0, NodeCount);
            Array.Clear(_holdXZ, 0, NodeCount);
            Array.Clear(_holdZZ, 0, NodeCount);
        }

        // A level force on a node.
        public void Push(int node, float x, float z)
        {
            _forceX[node] += x;
            _forceZ[node] += z;
        }

        // Something solid in the way of a node: it pushes back along the level direction (nx, nz) in proportion to how far
        // the node is in it, and goes on resisting whatever the node does next.
        public void Press(int node, float nx, float nz, float depth, float stiffness)
        {
            _forceX[node] += nx * depth * stiffness;
            _forceZ[node] += nz * depth * stiffness;
            _holdXX[node] += stiffness * nx * nx;
            _holdXZ[node] += stiffness * nx * nz;
            _holdZZ[node] += stiffness * nz * nz;
        }

        // A spring that draws a node by the given level offset, whichever way it lies.
        public void Draw(int node, float x, float z, float stiffness)
        {
            _forceX[node] += x * stiffness;
            _forceZ[node] += z * stiffness;
            _holdXX[node] += stiffness;
            _holdZZ[node] += stiffness;
        }


        // One step of the balance between drag, muscles and contacts.
        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        public void Step(float dt)
        {
            double cx = 0, cz = 0;
            for (var i = 0; i < NodeCount; i++)
            {
                cx += _nodes[i].x;
                cz += _nodes[i].z;
            }

            cx /= NodeCount;
            cz /= NodeCount;
            for (var i = 0; i < NodeCount; i++)
            {
                _x[i] = _nodes[i].x - cx;
                _z[i] = _nodes[i].z - cz;
            }

            _sxx[NodeCount] = _sxz[NodeCount] = _szz[NodeCount] = _sux[NodeCount] = _suz[NodeCount] = 0;
            _s2[NodeCount] = _sfx[NodeCount] = _sfz[NodeCount] = _st[NodeCount] = 0;
            for (var i = Segments; i >= 0; i--)
            {
                var a = Math.Max(i - 1, 0);
                var b = Math.Min(i + 1, Segments);
                var tx = _x[a] - _x[b];
                var tz = _z[a] - _z[b];
                var span = Math.Sqrt(tx * tx + tz * tz);
                if (span < 1e-9)
                {
                    tx = 1;
                    tz = 0;
                }
                else
                {
                    tx /= span;
                    tz /= span;
                }

                // The stretch of body this node stands for; where it rides on another body the ground does not hold it.
                var share = 0.5 * ((i > 0 ? _run[i - 1] : 0f) + (i < Segments ? _run[i] : 0f)) * (1.0 - (1.0 - RidingDrag) * _lift[i]);
                var across = _dragNormal * share;
                var along = _dragTangent * share;
                var cxx = across + (along - across) * tx * tx + dt * _holdXX[i];
                var cxz = (along - across) * tx * tz + dt * _holdXZ[i];
                var czz = across + (along - across) * tz * tz + dt * _holdZZ[i];
                var x = _x[i];
                var z = _z[i];
                _sxx[i] = _sxx[i + 1] + cxx;
                _sxz[i] = _sxz[i + 1] + cxz;
                _szz[i] = _szz[i + 1] + czz;
                _sux[i] = _sux[i + 1] + cxz * x - cxx * z;
                _suz[i] = _suz[i + 1] + czz * x - cxz * z;
                _s2[i] = _s2[i + 1] + czz * x * x - 2.0 * cxz * x * z + cxx * z * z;
                _sfx[i] = _sfx[i + 1] + _forceX[i];
                _sfz[i] = _sfz[i + 1] + _forceZ[i];
                _st[i] = _st[i + 1] + x * _forceZ[i] - z * _forceX[i];
            }

            // Unknowns: the head's two level coordinates, then a turn about each node but the last, which carries
            // everything behind it round. Only the upper triangle is filled.
            const int n = Unknowns;
            var m = _matrix;
            m[0] = _sxx[0];
            m[1] = _sxz[0];
            m[n + 1] = _szz[0];
            _right[0] = dt * _sfx[0];
            _right[1] = dt * _sfz[0];
            for (var r = 0; r < Segments; r++)
            {
                var j = r + 1;
                var column = 2 + r;
                var xr = _x[r];
                var zr = _z[r];
                m[column] = _sux[j] - (_sxz[j] * xr - _sxx[j] * zr);
                m[n + column] = _suz[j] - (_szz[j] * xr - _sxz[j] * zr);
                var torque = _st[j] - (xr * _sfz[j] - zr * _sfx[j]);
                var stiffness = r == 0 ? 0f : _firmness[r];
                _right[column] = dt * (torque - stiffness * (_joint[r] - _rest[r]));
                var row = column * n;
                for (var s = r; s < Segments; s++)
                {
                    var k = s + 1;
                    var xs = _x[s];
                    var zs = _z[s];
                    m[row + 2 + s] = _s2[k] - (xr + xs) * _suz[k] + (zr + zs) * _sux[k]
                        + _szz[k] * xr * xs - _sxz[k] * (xr * zs + zr * xs) + _sxx[k] * zr * zs;
                }

                m[row + column] += dt * stiffness + 1e-12;
            }

            SolveInPlace();

            _nodes[0].x += (float)_right[0];
            _nodes[0].z += (float)_right[1];
            _heading += (float)_right[2];
            if (_heading > Mathf.PI) _heading -= 2f * Mathf.PI;
            else if (_heading < -Mathf.PI) _heading += 2f * Mathf.PI;
            for (var r = 1; r < Segments; r++) _joint[r] = Mathf.Clamp(_joint[r] + (float)_right[2 + r], -SharpestJoint, SharpestJoint);
            Rebuild();
        }

        // What the body rests on under each node (the ground, or the back of another body): given by the owner before it
        // settles.
        public float[] Support => _support;

        // The body lies on what is under it by its weight and cannot be stretched. Where that drops or rises faster than
        // the body can bend, the body bridges it: each node is at least as high as its neighbours allow, and the nodes
        // come closer together along the ground by as much as they differ in height. With nothing under any part of it
        // the worm falls.
        public void Settle(float dt)
        {
            var steepest = SteepestLie * _spacing;
            for (var i = 0; i < NodeCount; i++) _lie[i] = _support[i] + _radii[i];
            for (var i = 1; i < NodeCount; i++) _lie[i] = Mathf.Max(_lie[i], _lie[i - 1] - steepest);
            for (var i = Segments - 1; i >= 0; i--) _lie[i] = Mathf.Max(_lie[i], _lie[i + 1] - steepest);

            var gap = float.MaxValue;
            for (var i = 0; i < NodeCount; i++) gap = Mathf.Min(gap, _nodes[i].y - _lie[i]);
            _fallSpeed = gap > FallGap && dt > 0f ? _fallSpeed + Gravity * dt : 0f;
            var drop = Mathf.Min(_fallSpeed * dt, Mathf.Max(0f, gap));
            var settle = dt > 0f ? 1f - Mathf.Exp(-dt / SettleSeconds) : 1f;
            for (var i = 0; i < NodeCount; i++)
                _nodes[i].y = _fallSpeed > 0f ? _nodes[i].y - drop : Mathf.Lerp(_nodes[i].y, _lie[i], settle);

            for (var i = 0; i < Segments; i++)
            {
                var rise = Mathf.Min(Mathf.Max(0f, Mathf.Abs(_nodes[i + 1].y - _nodes[i].y) - Unevenness * _spacing), 0.98f * _spacing);
                _run[i] = Mathf.Sqrt(_spacing * _spacing - rise * rise);
            }
        }

        public bool IsFalling => _fallSpeed > 0f;

        // The point of the centreline nearest to a point, on the level; returns the level distance to it.
        public float Nearest(Vector3 from, out int segment, out float along, out Vector3 on, out float radius)
        {
            var best = float.MaxValue;
            segment = 0;
            along = 0f;
            on = _nodes[0];
            radius = _radii[0];
            for (var i = 0; i < Segments; i++)
            {
                var ax = _nodes[i].x;
                var az = _nodes[i].z;
                var bx = _nodes[i + 1].x - ax;
                var bz = _nodes[i + 1].z - az;
                var t = Mathf.Clamp01(((from.x - ax) * bx + (from.z - az) * bz) / Mathf.Max(1e-12f, bx * bx + bz * bz));
                var dx = from.x - (ax + bx * t);
                var dz = from.z - (az + bz * t);
                var d = dx * dx + dz * dz;
                if (d >= best) continue;
                best = d;
                segment = i;
                along = t;
            }

            on = Vector3.Lerp(_nodes[segment], _nodes[segment + 1], along);
            radius = Mathf.Lerp(_radii[segment], _radii[segment + 1], along);
            return Mathf.Sqrt(best);
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void Rebuild()
        {
            var angle = _heading;
            for (var k = 0; k < Segments; k++)
            {
                if (k > 0) angle += _joint[k];
                var from = _nodes[k];
                _nodes[k + 1] = new Vector3(from.x + _run[k] * Mathf.Cos(angle), _nodes[k + 1].y, from.z + _run[k] * Mathf.Sin(angle));
            }
        }

        // Cholesky factorisation of the symmetric positive matrix held in its upper triangle, then the two triangular
        // solves; the answer replaces the right-hand side.
        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void SolveInPlace()
        {
            const int n = Unknowns;
            var m = _matrix;
            var b = _right;
            for (var i = 0; i < n; i++)
            {
                var row = i * n;
                var diagonal = m[row + i];
                for (var k = 0; k < i; k++)
                {
                    var u = m[k * n + i];
                    diagonal -= u * u;
                }

                diagonal = Math.Sqrt(Math.Max(diagonal, 1e-18));
                m[row + i] = diagonal;
                var inverse = 1.0 / diagonal;
                for (var j = i + 1; j < n; j++)
                {
                    var sum = m[row + j];
                    for (var k = 0; k < i; k++) sum -= m[k * n + i] * m[k * n + j];
                    m[row + j] = sum * inverse;
                }
            }

            for (var i = 0; i < n; i++)
            {
                var sum = b[i];
                for (var k = 0; k < i; k++) sum -= m[k * n + i] * b[k];
                b[i] = sum / m[i * n + i];
            }

            for (var i = n - 1; i >= 0; i--)
            {
                var row = i * n;
                var sum = b[i];
                for (var k = i + 1; k < n; k++) sum -= m[row + k] * b[k];
                b[i] = sum / m[row + i];
            }
        }
    }
}
