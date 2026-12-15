using SynapseWorld.Core.Extensions;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Worm;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Views
{
    // A translucent tube skinned onto the simulated centreline every frame.
    [DisallowMultipleComponent]
    public sealed class WormView : MonoBehaviour, IOrganismView
    {
        private const int Sides = 12;

        private MeshFilter _filter;
        private SphereCollider _collider;

        private IWormPose _pose;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector3[] _normals;

        public Collider Collider => _collider;

        public void Bind(IWormPose pose, Material material, MeshFilter filter, MeshRenderer meshRenderer, SphereCollider hitbox)
        {
            _pose = pose;
            _filter = filter;
            _collider = hitbox;
            _collider.radius = 0.55f;
            var rings = pose.Nodes.Count;
            _vertices = new Vector3[rings * (Sides + 1)];
            _normals = new Vector3[_vertices.Length];
            var uvs = new Vector2[_vertices.Length];
            var triangles = new int[(rings - 1) * Sides * 6];
            for (var r = 0; r < rings; r++)
            {
                for (var s = 0; s <= Sides; s++) uvs[r * (Sides + 1) + s] = new Vector2((float)s / Sides, (float)r / (rings - 1));
            }

            var t = 0;
            for (var r = 0; r < rings - 1; r++)
            {
                for (var s = 0; s < Sides; s++)
                {
                    var i = r * (Sides + 1) + s;
                    triangles[t++] = i;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + Sides + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + Sides + 2;
                    triangles[t++] = i + Sides + 1;
                }
            }

            _mesh = new Mesh { name = "Worm" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _filter.sharedMesh = _mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            Present();
        }

        public void Present()
        {
            var nodes = _pose.Nodes;
            var radii = _pose.Radii;
            var centre = nodes[nodes.Count / 2];
            transform.position = centre;
            for (var r = 0; r < nodes.Count; r++)
            {
                var tangent = (nodes[Mathf.Max(r - 1, 0)] - nodes[Mathf.Min(r + 1, nodes.Count - 1)]).normalized;
                var side = Vector3.Cross(Vector3.up, tangent).normalized;
                var up = Vector3.Cross(tangent, side).normalized;
                for (var s = 0; s <= Sides; s++)
                {
                    var a = (float)s / Sides * Mathf.PI * 2f;
                    var n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    _vertices[r * (Sides + 1) + s] = nodes[r] - centre + n * radii[r];
                    _normals[r * (Sides + 1) + s] = n;
                }
            }

            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            _mesh.SafeDestroy();
            if (this == null) return;
            gameObject.SafeDestroy();
        }
    }
}
