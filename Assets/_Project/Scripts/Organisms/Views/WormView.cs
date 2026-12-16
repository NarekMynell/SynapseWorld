using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Worm;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Views
{
    // The body as a closed tube round the simulated centreline, finer than the simulation: rounded at the nose, drawn
    // out to a fine point at the tail. Each vertex also says which way the head is and how thick the body is there
    // (tangent), and where it is round and along the body (uv), from which the shader finds the organs inside.
    [DisallowMultipleComponent]
    public sealed class WormView : MonoBehaviour, IOrganismView
    {
        private const int Sides = 18;
        private const int Rings = 60;
        private const float NoseLength = 0.026f;
        private const float TailLength = 0.02f;

        private readonly Vector3[] _centres = new Vector3[Rings];
        private readonly Vector3[] _forward = new Vector3[Rings];
        private readonly float[] _along = new float[Rings];
        private readonly float[] _thickness = new float[Rings];
        private readonly float[] _cos = new float[Sides + 1];
        private readonly float[] _sin = new float[Sides + 1];

        private IWormPose _pose;
        private Mesh _mesh;
        private SphereCollider _collider;
        private Vector3[] _vertices;
        private Vector3[] _normals;
        private Vector4[] _tangents;
        private IMaleWormPose _male;
        private Transform _fan;
        private Transform _spicules;

        public Collider Collider => _collider;

        public void Bind(IWormPose pose, Material material, MeshFilter filter, MeshRenderer meshRenderer, SphereCollider hitbox)
        {
            _pose = pose;
            _collider = hitbox;
            _collider.radius = 0.55f;
            for (var s = 0; s <= Sides; s++)
            {
                _cos[s] = Mathf.Cos((float)s / Sides * Mathf.PI * 2f);
                _sin[s] = Mathf.Sin((float)s / Sides * Mathf.PI * 2f);
            }

            // Rings stand closer together at the two ends, where the outline turns.
            for (var r = 0; r < Rings; r++) _along[r] = Mathf.Lerp((float)r / (Rings - 1), 0.5f - 0.5f * Mathf.Cos(Mathf.PI * r / (Rings - 1)), 0.75f);
            _vertices = new Vector3[Rings * (Sides + 1)];
            _normals = new Vector3[_vertices.Length];
            _tangents = new Vector4[_vertices.Length];
            var uvs = new Vector2[_vertices.Length];
            var triangles = new int[(Rings - 1) * Sides * 6];
            var t = 0;
            for (var r = 0; r < Rings; r++)
            {
                for (var s = 0; s <= Sides; s++)
                {
                    var i = r * (Sides + 1) + s;
                    uvs[i] = new Vector2((float)s / Sides, _along[r]);
                    if (r == Rings - 1 || s == Sides) continue;
                    triangles[t++] = i;
                    triangles[t++] = i + Sides + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + Sides + 1;
                    triangles[t++] = i + Sides + 2;
                }
            }

            _mesh = new Mesh { name = "Worm" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            filter.sharedMesh = _mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            Present();
        }

        // The male's tail, which rides on the end of the body.
        public void Dress(Transform fan, Transform spicules, IMaleWormPose pose)
        {
            _fan = fan;
            _spicules = spicules;
            _male = pose;
            PlaceFan();
        }

        public void Present()
        {
            var nodes = _pose.Nodes;
            var origin = nodes[nodes.Count / 2];
            transform.position = origin;
            for (var r = 0; r < Rings; r++)
            {
                _centres[r] = Along(nodes, _along[r]) - origin;
                _thickness[r] = Thickness(_pose.Radii, _along[r]);
            }

            for (var r = 0; r < Rings; r++)
            {
                var ahead = _centres[Mathf.Max(r - 1, 0)] - _centres[Mathf.Min(r + 1, Rings - 1)];
                _forward[r] = ahead.sqrMagnitude > 1e-14f ? ahead.normalized : r > 0 ? _forward[r - 1] : Vector3.forward;
            }

            // One frame is set up at mid-body and carried to both ends without twisting, so the surface never folds
            // whichever way the body points.
            var middle = Rings / 2;
            var up = Vector3.ProjectOnPlane(Vector3.up, _forward[middle]);
            up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.ProjectOnPlane(Vector3.right, _forward[middle]).normalized;
            var carried = up;
            for (var r = middle; r < Rings; r++) carried = Ring(r, carried);
            carried = up;
            for (var r = middle - 1; r >= 0; r--) carried = Ring(r, carried);

            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.tangents = _tangents;
            _mesh.RecalculateBounds();
            if (_fan != null) PlaceFan();
        }

        private void PlaceFan()
        {
            const int at = Rings - 8;
            var forward = _forward[at];
            // Worms lie on their side: the belly, and with it the open side of the fan, is turned along the ground.
            var belly = Vector3.Cross(Vector3.up, forward);
            belly = belly.sqrMagnitude > 1e-6f ? belly.normalized : Vector3.right;
            _fan.localPosition = _centres[Rings - 1] + forward * 0.02f;
            _fan.localRotation = Quaternion.LookRotation(forward, Vector3.Slerp(Vector3.up, belly, 0.35f));
            _spicules.localScale = new Vector3(1f, 1f, 1f) * Mathf.Max(0.001f, _male.Spicules);
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            shapes.Add(new DrawnShape(_mesh, transform.localToWorldMatrix));
            if (_fan != null) shapes.Add(new DrawnShape(_fan.GetComponent<MeshFilter>().sharedMesh, _fan.localToWorldMatrix));
        }

        public void Dispose()
        {
            _mesh.SafeDestroy();
            if (this == null) return;
            gameObject.SafeDestroy();
        }

        private Vector3 Ring(int r, Vector3 carried)
        {
            var forward = _forward[r];
            var up = Vector3.ProjectOnPlane(carried, forward);
            up = up.sqrMagnitude > 1e-8f ? up.normalized : carried;
            var side = Vector3.Cross(up, forward);
            var before = Mathf.Max(r - 1, 0);
            var after = Mathf.Min(r + 1, Rings - 1);
            var length = Mathf.Max(1e-5f, Vector3.Distance(_centres[before], _centres[after]));
            // Toward the tail the body widens or narrows; the normals lean with it.
            var slope = (_thickness[after] - _thickness[before]) / length;
            var radius = _thickness[r];
            var tangent = new Vector4(forward.x, forward.y, forward.z, radius);
            var end = r == 0 ? forward : r == Rings - 1 ? -forward : Vector3.zero;
            for (var s = 0; s <= Sides; s++)
            {
                var i = r * (Sides + 1) + s;
                var outward = side * _cos[s] + up * _sin[s];
                _vertices[i] = _centres[r] + outward * radius;
                _normals[i] = end != Vector3.zero ? end : (outward + forward * slope).normalized;
                _tangents[i] = tangent;
            }

            return up;
        }

        // Catmull-Rom through the simulated nodes.
        private static Vector3 Along(IReadOnlyList<Vector3> nodes, float s)
        {
            var last = nodes.Count - 1;
            var x = s * last;
            var i = Mathf.Min((int)x, last - 1);
            var t = x - i;
            var a = nodes[Mathf.Max(i - 1, 0)];
            var b = nodes[i];
            var c = nodes[i + 1];
            var d = nodes[Mathf.Min(i + 2, last)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        private static float Thickness(IReadOnlyList<float> radii, float s)
        {
            var last = radii.Count - 1;
            var x = s * last;
            var i = Mathf.Min((int)x, last - 1);
            var radius = Mathf.Lerp(radii[i], radii[i + 1], x - i);
            if (s < NoseLength) radius *= Mathf.Sqrt(Mathf.Max(0f, 1f - (1f - s / NoseLength) * (1f - s / NoseLength)));
            if (s > 1f - TailLength) radius *= Mathf.Sqrt(Mathf.Max(0f, (1f - s) / TailLength));
            return radius;
        }
    }
}
