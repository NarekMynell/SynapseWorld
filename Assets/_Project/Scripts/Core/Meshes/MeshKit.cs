using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Core.Meshes
{
    // Stateless procedural geometry. Every mesh it returns belongs to the caller, who destroys it.
    // Vertex colour red carries a bending weight (0 at the anchored base, 1 at the free end) where it applies.
    public static class MeshKit
    {
        public static Mesh Ellipsoid(Vector3 radii, int longitude = 24, int latitude = 16)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (var y = 0; y <= latitude; y++)
            {
                var v = (float)y / latitude;
                var theta = v * Mathf.PI;
                for (var x = 0; x <= longitude; x++)
                {
                    var u = (float)x / longitude;
                    var phi = u * Mathf.PI * 2f;
                    var unit = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    vertices.Add(Vector3.Scale(unit, radii));
                    normals.Add(new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }

            var triangles = ShellTriangles(longitude, latitude);
            return Build("Ellipsoid", vertices, normals, uvs, null, triangles);
        }

        // `grain` is how fine the unevenness is: low for broad, worn shapes, high for broken ones.
        public static Mesh Rock(float radius, int seed, float roughness = 0.35f, int subdivisions = 2, Vector3? squash = null, float grain = 1.6f)
        {
            Icosphere(subdivisions, out var vertices, out var triangles);
            var scale = squash ?? new Vector3(1f, 0.7f, 0.9f);
            var offset = new Vector3(seed * 1.31f, seed * 0.77f, seed * 2.13f);
            for (var i = 0; i < vertices.Count; i++)
            {
                var d = vertices[i];
                var n = Noise(d * grain + offset) * 0.65f + Noise(d * grain * 2.56f + offset * 1.7f) * 0.35f;
                vertices[i] = Vector3.Scale(d, scale) * radius * (1f + (n - 0.5f) * 2f * roughness);
            }

            var built = Build("Rock", vertices, null, PlanarUv(vertices, 0.1f), null, triangles);
            built.RecalculateNormals();
            return built;
        }

        public static Mesh Blade(float width, float height, int segments, float curl, float twist = 0.3f)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            for (var s = 0; s <= segments; s++)
            {
                var t = (float)s / segments;
                var w = width * (1f - t * t * 0.92f) * 0.5f;
                var bend = curl * t * t * height;
                var angle = twist * t;
                var across = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var centre = new Vector3(0f, t * height * (1f - curl * 0.25f * t), bend);
                vertices.Add(centre - across * w);
                vertices.Add(centre + across * w);
                uvs.Add(new Vector2(0f, t));
                uvs.Add(new Vector2(1f, t));
                colours.Add(new Color(t, 0, 0, 1));
                colours.Add(new Color(t, 0, 0, 1));
            }

            var triangles = StripTriangles(segments);
            var mesh = Build("Blade", vertices, null, uvs, colours, triangles);
            mesh.RecalculateNormals();
            return mesh;
        }

        // A leaf blade along +Z with a folded midrib and a gentle arch; uv.x across, uv.y base to tip.
        public static Mesh Leaf(float length, float width, int segments, float arch, float fold, float tipSharpness = 1.2f)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            const int across = 4;
            for (var s = 0; s <= segments; s++)
            {
                var t = (float)s / segments;
                var half = width * 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))), tipSharpness);
                var y = arch * Mathf.Sin(t * Mathf.PI * 0.9f) * length;
                for (var a = 0; a <= across; a++)
                {
                    var u = (float)a / across;
                    var x = (u - 0.5f) * 2f * half;
                    var lift = fold * Mathf.Abs(x);
                    vertices.Add(new Vector3(x, y + lift, t * length));
                    uvs.Add(new Vector2(u, t));
                    colours.Add(new Color(t, 0, 0, 1));
                }
            }

            var triangles = GridTriangles(across, segments);
            var mesh = Build("Leaf", vertices, null, uvs, colours, triangles);
            mesh.RecalculateNormals();
            return mesh;
        }

        // A tube following a path; radius per path point. uv.x around, uv.y along; colour red = fraction along.
        public static Mesh Tube(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, bool capEnds = true)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            var frameUp = Vector3.up;
            for (var p = 0; p < path.Count; p++)
            {
                var forward = (path[Mathf.Min(p + 1, path.Count - 1)] - path[Mathf.Max(p - 1, 0)]).normalized;
                if (forward.sqrMagnitude < 1e-8f) forward = Vector3.forward;
                if (Mathf.Abs(Vector3.Dot(forward, frameUp)) > 0.95f) frameUp = Vector3.right;
                var right = Vector3.Cross(frameUp, forward).normalized;
                frameUp = Vector3.Cross(forward, right).normalized;
                var t = path.Count > 1 ? (float)p / (path.Count - 1) : 0f;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)s / sides * Mathf.PI * 2f;
                    var n = right * Mathf.Cos(a) + frameUp * Mathf.Sin(a);
                    vertices.Add(path[p] + n * radii[p]);
                    normals.Add(n);
                    uvs.Add(new Vector2((float)s / sides, t));
                    colours.Add(new Color(t, 0, 0, 1));
                }
            }

            var triangles = ShellTriangles(sides, path.Count - 1);
            if (capEnds)
            {
                AddCap(vertices, normals, uvs, colours, triangles, path[0], (path[0] - path[1]).normalized, 0, sides, true, true);
                var last = path.Count - 1;
                AddCap(vertices, normals, uvs, colours, triangles, path[last], (path[last] - path[last - 1]).normalized, last * (sides + 1), sides, false, true);
            }

            return Build("Tube", vertices, normals, uvs, colours, triangles);
        }

        // A smooth closed body along +Z from elliptical cross-sections, each with its own width, back and belly.
        // Vertex colour red and uv.y run along the body; uv.x runs around it.
        public static Mesh Loft(IReadOnlyList<LoftSection> sections, int sides)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            var from = sections[0].Along;
            var span = Mathf.Max(1e-6f, sections[sections.Count - 1].Along - from);
            for (var i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                var before = sections[Mathf.Max(i - 1, 0)];
                var after = sections[Mathf.Min(i + 1, sections.Count - 1)];
                var run = Mathf.Max(1e-6f, after.Along - before.Along);
                var t = (section.Along - from) / span;
                for (var k = 0; k <= sides; k++)
                {
                    var a = (float)k / sides * Mathf.PI * 2f;
                    var sin = Mathf.Sin(a);
                    var cos = Mathf.Cos(a);
                    var height = sin >= 0f ? section.Above : section.Below;
                    vertices.Add(new Vector3(cos * section.HalfWidth, section.Lift + sin * height, section.Along));
                    // Outward normal of the ellipse, leaned along the body by how fast the section grows.
                    var growth = ((sin >= 0f ? after.Above : after.Below) - (sin >= 0f ? before.Above : before.Below)) / run;
                    var outward = new Vector3(cos * Mathf.Max(height, 1e-4f), sin * Mathf.Max(section.HalfWidth, 1e-4f), 0f).normalized;
                    normals.Add(new Vector3(outward.x, outward.y, -growth).normalized);
                    uvs.Add(new Vector2((float)k / sides, t));
                    colours.Add(new Color(t, 0, 0, 1));
                }
            }

            var triangles = ShellTriangles(sides, sections.Count - 1);
            var first = sections[0];
            var last = sections[sections.Count - 1];
            AddCap(vertices, normals, uvs, colours, triangles, new Vector3(0f, first.Lift, first.Along), Vector3.back, 0, sides, true, false);
            AddCap(vertices, normals, uvs, colours, triangles, new Vector3(0f, last.Lift, last.Along), Vector3.forward, (sections.Count - 1) * (sides + 1), sides, false, false);
            return Build("Loft", vertices, normals, uvs, colours, triangles);
        }

        // More cross-sections along the same smooth outline (Catmull-Rom through the given ones).
        public static LoftSection[] Smooth(IReadOnlyList<LoftSection> sections, int count)
        {
            var result = new LoftSection[count];
            var last = sections.Count - 1;
            for (var i = 0; i < count; i++)
            {
                var x = (float)i / (count - 1) * last;
                var k = Mathf.Min((int)x, last - 1);
                var t = x - k;
                var a = sections[Mathf.Max(k - 1, 0)];
                var b = sections[k];
                var c = sections[k + 1];
                var d = sections[Mathf.Min(k + 2, last)];
                float Through(float p, float q, float r, float u) =>
                    0.5f * (2f * q + (r - p) * t + (2f * p - 5f * q + 4f * r - u) * t * t + (3f * q - p - 3f * r + u) * t * t * t);
                result[i] = new LoftSection(Through(a.Along, b.Along, c.Along, d.Along), Mathf.Max(1e-4f, Through(a.HalfWidth, b.HalfWidth, c.HalfWidth, d.HalfWidth)),
                    Mathf.Max(1e-4f, Through(a.Above, b.Above, c.Above, d.Above)), Mathf.Max(1e-4f, Through(a.Below, b.Below, c.Below, d.Below)), Through(a.Lift, b.Lift, c.Lift, d.Lift));
            }

            return result;
        }

        public static Mesh Disc(float radius, int segments, float dome = 0f)
        {
            var vertices = new List<Vector3> { new Vector3(0f, dome, 0f) };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangles = new List<int>();
            for (var s = 0; s <= segments; s++)
            {
                var a = (float)s / segments * Mathf.PI * 2f;
                vertices.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                if (s > 0) triangles.AddRange(new[] { 0, s + 1, s });
            }

            var mesh = Build("Disc", vertices, null, uvs, null, triangles);
            mesh.RecalculateNormals();
            return mesh;
        }

        public static Mesh Box(Vector3 size)
        {
            var h = size * 0.5f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var faces = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in faces)
            {
                var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                var v = Vector3.Cross(n, u);
                var start = vertices.Count;
                for (var i = 0; i < 4; i++)
                {
                    var su = (i == 1 || i == 2) ? 1f : -1f;
                    var sv = i >= 2 ? 1f : -1f;
                    vertices.Add(Vector3.Scale(n + u * su + v * sv, h));
                    normals.Add(n);
                    uvs.Add(new Vector2(su * 0.5f + 0.5f, sv * 0.5f + 0.5f));
                }

                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            return Build("Box", vertices, normals, uvs, null, triangles);
        }

        public static Mesh Combine(IReadOnlyList<Mesh> meshes, IReadOnlyList<Matrix4x4> transforms, string name)
        {
            var combine = new CombineInstance[meshes.Count];
            for (var i = 0; i < meshes.Count; i++) combine[i] = new CombineInstance { mesh = meshes[i], transform = transforms[i] };
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static float Noise(Vector3 p)
        {
            var a = Mathf.PerlinNoise(p.x + 0.31f, p.y + 1.71f);
            var b = Mathf.PerlinNoise(p.y + 3.07f, p.z + 0.53f);
            var c = Mathf.PerlinNoise(p.z + 2.19f, p.x + 4.41f);
            return (a + b + c) / 3f;
        }

        private static void Icosphere(int subdivisions, out List<Vector3> vertices, out List<int> triangles)
        {
            var t = (1f + Mathf.Sqrt(5f)) / 2f;
            vertices = new List<Vector3>
            {
                new Vector3(-1, t, 0).normalized, new Vector3(1, t, 0).normalized, new Vector3(-1, -t, 0).normalized, new Vector3(1, -t, 0).normalized,
                new Vector3(0, -1, t).normalized, new Vector3(0, 1, t).normalized, new Vector3(0, -1, -t).normalized, new Vector3(0, 1, -t).normalized,
                new Vector3(t, 0, -1).normalized, new Vector3(t, 0, 1).normalized, new Vector3(-t, 0, -1).normalized, new Vector3(-t, 0, 1).normalized,
            };
            triangles = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (var s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var next = new List<int>(triangles.Count * 4);
                for (var i = 0; i < triangles.Count; i += 3)
                {
                    var a = Midpoint(triangles[i], triangles[i + 1], vertices, cache);
                    var b = Midpoint(triangles[i + 1], triangles[i + 2], vertices, cache);
                    var c = Midpoint(triangles[i + 2], triangles[i], vertices, cache);
                    next.AddRange(new[] { triangles[i], a, c, triangles[i + 1], b, a, triangles[i + 2], c, b, a, b, c });
                }

                triangles = next;
            }
        }

        private static int Midpoint(int a, int b, List<Vector3> vertices, Dictionary<long, int> cache)
        {
            var key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out var index)) return index;
            vertices.Add(((vertices[a] + vertices[b]) * 0.5f).normalized);
            index = vertices.Count - 1;
            cache[key] = index;
            return index;
        }

        // A closed surface whose rings run round its axis: the faces look outward.
        private static List<int> ShellTriangles(int columns, int rows)
        {
            var triangles = new List<int>(columns * rows * 6);
            var stride = columns + 1;
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var i = r * stride + c;
                    triangles.AddRange(new[] { i, i + 1, i + stride, i + 1, i + stride + 1, i + stride });
                }
            }

            return triangles;
        }

        // A sheet lying in XZ: the faces look up.
        private static List<int> GridTriangles(int columns, int rows)
        {
            var triangles = new List<int>(columns * rows * 6);
            var stride = columns + 1;
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var i = r * stride + c;
                    triangles.AddRange(new[] { i, i + stride, i + 1, i + 1, i + stride, i + stride + 1 });
                }
            }

            return triangles;
        }

        private static List<int> StripTriangles(int segments)
        {
            var triangles = new List<int>(segments * 6);
            for (var s = 0; s < segments; s++)
            {
                var i = s * 2;
                triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }

            return triangles;
        }

        // Closes one end. A sawn-off end (flat) has its own rim, so it is lit as the plane it is; sharing the rim with the
        // side would shade it like a bowl. The end of a rounded body shares it.
        private static void AddCap(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Color> colours, List<int> triangles,
            Vector3 centre, Vector3 normal, int ringStart, int sides, bool flip, bool flat)
        {
            if (flat)
            {
                var rim = vertices.Count;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)s / sides * Mathf.PI * 2f;
                    vertices.Add(vertices[ringStart + s]);
                    normals.Add(normal);
                    uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a)));
                    colours.Add(colours[ringStart + s]);
                }

                ringStart = rim;
            }

            var centreIndex = vertices.Count;
            vertices.Add(centre);
            normals.Add(normal);
            uvs.Add(flat ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, flip ? 0f : 1f));
            colours.Add(new Color(flip ? 0f : 1f, 0, 0, 1));
            for (var s = 0; s < sides; s++)
            {
                if (flip) triangles.AddRange(new[] { centreIndex, ringStart + s + 1, ringStart + s });
                else triangles.AddRange(new[] { centreIndex, ringStart + s, ringStart + s + 1 });
            }
        }

        private static List<Vector2> PlanarUv(List<Vector3> vertices, float scale)
        {
            var uvs = new List<Vector2>(vertices.Count);
            foreach (var v in vertices) uvs.Add(new Vector2(v.x * scale, v.z * scale + v.y * scale * 0.5f));
            return uvs;
        }

        private static Mesh Build(string name, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Color> colours, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            if (normals != null) mesh.SetNormals(normals);
            if (uvs != null) mesh.SetUVs(0, uvs);
            if (colours != null) mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            if (normals == null) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
