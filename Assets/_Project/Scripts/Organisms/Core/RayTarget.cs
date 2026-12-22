using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // A mesh that rays are sent at while the bodies are built. Its triangles are taken in runs of neighbours, each with
    // the box it lies in, so that a ray looks only into the few it passes.
    internal readonly struct RayTarget
    {
        private const int Run = 32 * 3;

        private readonly Vector3[] _vertices;
        private readonly int[] _triangles;
        private readonly Bounds[] _boxes;

        public RayTarget(Mesh mesh)
        {
            _vertices = mesh.vertices;
            _triangles = mesh.triangles;
            _boxes = new Bounds[(_triangles.Length + Run - 1) / Run];
            for (var box = 0; box < _boxes.Length; box++)
            {
                var around = new Bounds(_vertices[_triangles[box * Run]], Vector3.zero);
                for (var i = box * Run; i < Mathf.Min((box + 1) * Run, _triangles.Length); i++) around.Encapsulate(_vertices[_triangles[i]]);
                // A flat run has a box without thickness, which a ray in its plane could miss.
                around.Expand(1e-4f);
                _boxes[box] = around;
            }
        }

        // Where a ray first meets the mesh.
        public bool TryHit(Vector3 from, Vector3 direction, out Vector3 point)
        {
            var ray = new Ray(from, direction);
            var nearest = float.MaxValue;
            for (var box = 0; box < _boxes.Length; box++)
            {
                if (!_boxes[box].IntersectRay(ray)) continue;
                for (var i = box * Run; i < Mathf.Min((box + 1) * Run, _triangles.Length); i += 3)
                {
                    var a = _vertices[_triangles[i]];
                    var ab = _vertices[_triangles[i + 1]] - a;
                    var ac = _vertices[_triangles[i + 2]] - a;
                    var p = Vector3.Cross(direction, ac);
                    var det = Vector3.Dot(ab, p);
                    if (Mathf.Abs(det) < 1e-12f) continue;
                    var t = from - a;
                    var u = Vector3.Dot(t, p) / det;
                    if (u < 0f || u > 1f) continue;
                    var q = Vector3.Cross(t, ab);
                    var v = Vector3.Dot(direction, q) / det;
                    if (v < 0f || u + v > 1f) continue;
                    var far = Vector3.Dot(ac, q) / det;
                    if (far > 0f && far < nearest) nearest = far;
                }
            }

            point = nearest < float.MaxValue ? from + direction * nearest : from;
            return nearest < float.MaxValue;
        }
    }
}
