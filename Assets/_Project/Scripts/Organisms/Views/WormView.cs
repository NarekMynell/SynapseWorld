using System.Collections.Generic;
using System.Runtime.InteropServices;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Worm;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Views
{
    // The body as a closed tube round the simulated centreline, finer than the simulation: rounded at the nose, drawn
    // out to a fine point at the tail. Each vertex also says which way the head is and how thick the body is there
    // (tangent), and where it is round and along the body (uv), from which the shader finds the organs inside.
    // The tube is written every frame into one block of memory that goes to the graphics card as it is.
    [DisallowMultipleComponent]
    public sealed class WormView : MonoBehaviour, IOrganismView
    {
        private const int Sides = 18;
        private const int Rings = 60;
        private const int Round = Sides + 1;
        private const float NoseLength = 0.026f;
        private const float HoldPerGirth = 12.7f;
        private const float SmallestHold = 0.15f;
        private const float TailLength = 0.02f;
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        private static readonly int MirrorId = Shader.PropertyToID("_Mirror");
        private static readonly int EggsId = Shader.PropertyToID("_Eggs");

        private readonly Vector3[] _centres = new Vector3[Rings];
        private readonly Vector3[] _forward = new Vector3[Rings];
        private readonly float[] _along = new float[Rings];
        private readonly float[] _thickness = new float[Rings];
        private readonly float[] _cos = new float[Round];
        private readonly float[] _sin = new float[Round];

        private IWormPose _pose;
        private Vector3[] _path;
        private float[] _girth;
        private Mesh _mesh;
        private NativeArray<Vertex> _tube;
        private SphereCollider _collider;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _look;
        private int _eggs = -1;
        private IMaleWormPose _male;
        private Transform _fan;
        private MeshFilter _fanMesh;
        private Transform _spicules;

        public Collider Collider => _collider;

        public void Bind(IWormPose pose, Material material, MeshFilter filter, MeshRenderer meshRenderer, SphereCollider hitbox)
        {
            _pose = pose;
            _path = new Vector3[pose.Nodes.Count];
            _girth = new float[pose.Radii.Count];
            _collider = hitbox;
            for (var s = 0; s <= Sides; s++)
            {
                _cos[s] = Mathf.Cos((float)s / Sides * Mathf.PI * 2f);
                _sin[s] = Mathf.Sin((float)s / Sides * Mathf.PI * 2f);
            }

            // Rings stand closer together at the two ends, where the outline turns.
            for (var r = 0; r < Rings; r++) _along[r] = Mathf.Lerp((float)r / (Rings - 1), 0.5f - 0.5f * Mathf.Cos(Mathf.PI * r / (Rings - 1)), 0.75f);
            const int count = Rings * Round;
            var uvs = new NativeArray<Vector2>(count, Allocator.Temp);
            var triangles = new NativeArray<ushort>((Rings - 1) * Sides * 6, Allocator.Temp);
            var t = 0;
            for (var r = 0; r < Rings; r++)
            {
                for (var s = 0; s <= Sides; s++)
                {
                    var i = r * Round + s;
                    uvs[i] = new Vector2((float)s / Sides, _along[r]);
                    if (r == Rings - 1 || s == Sides) continue;
                    triangles[t++] = (ushort)i;
                    triangles[t++] = (ushort)(i + Round);
                    triangles[t++] = (ushort)(i + 1);
                    triangles[t++] = (ushort)(i + 1);
                    triangles[t++] = (ushort)(i + Round);
                    triangles[t++] = (ushort)(i + Round + 1);
                }
            }

            _mesh = new Mesh { name = "Worm" };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(count,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4, 0),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1));
            _mesh.SetVertexBufferData(uvs, 0, 0, count, 1);
            _mesh.SetIndexBufferParams(triangles.Length, IndexFormat.UInt16);
            _mesh.SetIndexBufferData(triangles, 0, 0, triangles.Length);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, triangles.Length), MeshUpdateFlags.DontRecalculateBounds);
            uvs.Dispose();
            triangles.Dispose();
            _tube = new NativeArray<Vertex>(count, Allocator.Persistent);
            filter.sharedMesh = _mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            _renderer = meshRenderer;
            _look = new MaterialPropertyBlock();
            // The first side of the tube lies to the right of the way to the head; the organs are laid out with the back there.
            _look.SetFloat(MirrorId, -pose.Belly);
            Present();
        }

        // The male's tail, which rides on the end of the body.
        public void Dress(Transform fan, Transform spicules, IMaleWormPose pose)
        {
            _fan = fan;
            _fanMesh = fan.GetComponent<MeshFilter>();
            _spicules = spicules;
            _male = pose;
            fan.gameObject.SetActive(pose.Mature);
            if (pose.Mature) PlaceFan();
        }

        public void Present()
        {
            var nodes = _pose.Nodes;
            var radii = _pose.Radii;
            for (var i = 0; i < _path.Length; i++)
            {
                _path[i] = nodes[i];
                _girth[i] = radii[i];
            }

            var origin = _path[_path.Length / 2];
            transform.position = origin;
            var widest = 0f;
            var low = Vector3.zero;
            var high = Vector3.zero;
            for (var r = 0; r < Rings; r++)
            {
                var centre = Along(_path, _along[r]) - origin;
                _centres[r] = centre;
                _thickness[r] = Thickness(_girth, _along[r]);
                widest = Mathf.Max(widest, _thickness[r]);
                low = Vector3.Min(low, centre);
                high = Vector3.Max(high, centre);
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

            _mesh.SetVertexBufferData(_tube, 0, 0, _tube.Length, 0, Quiet);
            var size = high - low;
            _mesh.bounds = new Bounds((low + high) * 0.5f, new Vector3(size.x + 2f * widest, size.y + 2f * widest, size.z + 2f * widest));
            if (_eggs != _pose.Eggs)
            {
                _eggs = _pose.Eggs;
                _look.SetFloat(EggsId, _eggs);
                _renderer.SetPropertyBlock(_look);
            }

            // What a pointer takes hold of reaches a little beyond the body, and never shrinks to nothing on a hatchling.
            _collider.radius = Mathf.Max(SmallestHold, HoldPerGirth * radii[radii.Count / 2]);
            if (_fan == null) return;
            if (_fan.gameObject.activeSelf != _male.Mature) _fan.gameObject.SetActive(_male.Mature);
            if (_male.Mature) PlaceFan();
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
            if (_fan != null && _fan.gameObject.activeSelf) shapes.Add(new DrawnShape(_fanMesh.sharedMesh, _fan.localToWorldMatrix));
        }

        public void Dispose()
        {
            if (_tube.IsCreated) _tube.Dispose();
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
            // Toward the tail the body widens or narrows; the normals lean with it. Round the body and along it are at
            // right angles, so one length serves the whole ring.
            var slope = (_thickness[after] - _thickness[before]) / length;
            var lean = 1f / Mathf.Sqrt(1f + slope * slope);
            var radius = _thickness[r];
            var centre = _centres[r];
            var tangent = new Vector4(forward.x, forward.y, forward.z, radius);
            var capped = r == 0 || r == Rings - 1;
            var cap = r == 0 ? forward : -forward;
            var start = r * Round;
            for (var s = 0; s <= Sides; s++)
            {
                var c = _cos[s];
                var n = _sin[s];
                var x = side.x * c + up.x * n;
                var y = side.y * c + up.y * n;
                var z = side.z * c + up.z * n;
                Vertex vertex;
                vertex.Position = new Vector3(centre.x + x * radius, centre.y + y * radius, centre.z + z * radius);
                vertex.Normal = capped ? cap : new Vector3((x + forward.x * slope) * lean, (y + forward.y * slope) * lean, (z + forward.z * slope) * lean);
                vertex.Tangent = tangent;
                _tube[start + s] = vertex;
            }

            return up;
        }

        // Catmull-Rom through the simulated nodes.
        private static Vector3 Along(Vector3[] nodes, float s)
        {
            var last = nodes.Length - 1;
            var x = s * last;
            var i = Mathf.Min((int)x, last - 1);
            var t = x - i;
            var a = nodes[Mathf.Max(i - 1, 0)];
            var b = nodes[i];
            var c = nodes[i + 1];
            var d = nodes[Mathf.Min(i + 2, last)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        private static float Thickness(float[] radii, float s)
        {
            var last = radii.Length - 1;
            var x = s * last;
            var i = Mathf.Min((int)x, last - 1);
            var radius = Mathf.Lerp(radii[i], radii[i + 1], x - i);
            if (s < NoseLength) radius *= Mathf.Sqrt(Mathf.Max(0f, 1f - (1f - s / NoseLength) * (1f - s / NoseLength)));
            if (s > 1f - TailLength) radius *= Mathf.Sqrt(Mathf.Max(0f, (1f - s) / TailLength));
            return radius;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector4 Tangent;
        }
    }
}
