using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Core.Meshes
{
    // Joins parts into one mesh, so that a body made of many pieces is drawn at once. Mirrored parts keep their faces
    // outward. Vertex colours are given per part, as a function of the place in the part's own frame.
    public sealed class MeshAssembly
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        public IReadOnlyList<Vector3> Vertices => _vertices;

        public IReadOnlyList<Vector3> Normals => _normals;

        public IReadOnlyList<int> Triangles => _triangles;

        public MeshAssembly Add(Mesh part, Matrix4x4 place, Func<Vector3, Vector3, Color> paint = null)
        {
            var first = _vertices.Count;
            var vertices = part.vertices;
            var normals = part.normals;
            var uvs = part.uv;
            var lean = place.inverse.transpose;
            for (var i = 0; i < vertices.Length; i++)
            {
                _vertices.Add(place.MultiplyPoint3x4(vertices[i]));
                _normals.Add(lean.MultiplyVector(normals[i]).normalized);
                _uvs.Add(i < uvs.Length ? uvs[i] : Vector2.zero);
                _colours.Add(paint?.Invoke(vertices[i], normals[i]) ?? Color.clear);
            }

            var mirrored = place.determinant < 0f;
            var triangles = part.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                _triangles.Add(first + triangles[i]);
                _triangles.Add(first + triangles[mirrored ? i + 2 : i + 1]);
                _triangles.Add(first + triangles[mirrored ? i + 1 : i + 2]);
            }

            return this;
        }

        // A hair: a thin three-sided spike, bent once along its length.
        public void AddHair(Vector3 root, Vector3 direction, Vector3 droop, float length, float thickness, Color colour)
        {
            var tip = root + direction * length + droop * (length * 0.35f);
            var middle = root + direction * (length * 0.55f);
            var across = Vector3.Cross(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var other = Vector3.Cross(direction, across);
            var first = _vertices.Count;
            for (var ring = 0; ring < 2; ring++)
            {
                for (var k = 0; k < 3; k++)
                {
                    var a = k * Mathf.PI * 2f / 3f;
                    var outward = across * Mathf.Cos(a) + other * Mathf.Sin(a);
                    Put((ring == 0 ? root : middle) + outward * (thickness * (ring == 0 ? 1f : 0.65f)), outward, colour);
                }
            }

            Put(tip, (tip - middle).normalized, colour);
            for (var k = 0; k < 3; k++)
            {
                var next = (k + 1) % 3;
                _triangles.AddRange(new[] { first + k, first + next, first + 3 + k, first + next, first + 3 + next, first + 3 + k, first + 3 + k, first + 3 + next, first + 6 });
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Put(Vector3 position, Vector3 normal, Color colour)
        {
            _vertices.Add(position);
            _normals.Add(normal);
            _uvs.Add(Vector2.zero);
            _colours.Add(colour);
        }
    }
}
