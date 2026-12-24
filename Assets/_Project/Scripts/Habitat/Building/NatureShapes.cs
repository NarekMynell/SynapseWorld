using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using UnityEngine;

namespace SynapseWorld.Habitat.Building
{
    // Shapes of the things that lie about in the tank, each with the solid pieces its collider is made of. A collider is
    // cut from the visible mesh itself, so what an animal stands on, what a stone comes to rest on and what is seen are
    // one and the same surface. Every mesh belongs to the caller.
    internal static class NatureShapes
    {
        private const float LeafThickness = 0.25f;

        // A water-worn pebble: rounded, flattened, with only broad unevenness. Its convex collider is the same shape one
        // subdivision coarser, which lies within a few hundredths of the visible surface.
        public static Mesh Pebble(int seed, int detail) => MeshKit.Rock(1f, seed, 0.11f, detail, new Vector3(1f, 0.62f, 0.8f), 0.9f);

        public static Mesh Grain(int seed, int detail) => MeshKit.Rock(1f, seed, 0.3f, detail, new Vector3(1f, 0.8f, 0.9f), 1.4f);

        // A dead leaf, centred on its own middle, lying along Z. Drying rolls it along its length and lifts its edges.
        public static Mesh DeadLeaf(float length, float width, float widest, float roll, float cup, int seed, int along, int across)
        {
            var vertices = new Vector3[(along + 1) * (across + 1)];
            var uvs = new Vector2[vertices.Length];
            var colours = new Color[vertices.Length];
            var point = Vector3.zero;
            for (var s = 0; s <= along; s++)
            {
                var t = (float)s / along;
                var bend = roll * (t - 0.35f) * (0.7f + 0.6f * MeshKit.Noise(new Vector3(seed * 0.7f, t * 1.5f, 0.3f)));
                var forward = new Vector3(0f, Mathf.Sin(bend), Mathf.Cos(bend));
                if (s > 0) point += forward * (length / along);
                var up = new Vector3(0f, Mathf.Cos(bend), -Mathf.Sin(bend));
                var half = 0.5f * width * Outline(t, widest);
                for (var a = 0; a <= across; a++)
                {
                    var u = (float)a / across * 2f - 1f;
                    var wave = (MeshKit.Noise(new Vector3(t * 3.1f + seed, u * 0.8f, seed * 0.37f)) - 0.5f) * width * 0.16f * Mathf.Abs(u);
                    // Across, the blade is an arc: the edge comes up and in.
                    var angle = u * cup;
                    var reach = Mathf.Abs(cup) > 0.01f ? Mathf.Sin(angle) / cup : u;
                    var lift = Mathf.Abs(cup) > 0.01f ? (1f - Mathf.Cos(angle)) / cup : 0f;
                    var i = s * (across + 1) + a;
                    vertices[i] = point + Vector3.right * (reach * half) + up * (lift * half + wave);
                    uvs[i] = new Vector2((u + 1f) * 0.5f, t);
                    colours[i] = new Color(0f, 0f, 0f, 1f);
                }
            }

            var centre = Vector3.zero;
            foreach (var v in vertices) centre += v;
            centre /= vertices.Length;
            for (var i = 0; i < vertices.Length; i++) vertices[i] -= centre;

            var triangles = new int[along * across * 6];
            var k = 0;
            for (var s = 0; s < along; s++)
            {
                for (var a = 0; a < across; a++)
                {
                    var i = s * (across + 1) + a;
                    triangles[k++] = i;
                    triangles[k++] = i + across + 1;
                    triangles[k++] = i + 1;
                    triangles[k++] = i + 1;
                    triangles[k++] = i + across + 1;
                    triangles[k++] = i + across + 2;
                }
            }

            var mesh = new Mesh { name = "Dead leaf", vertices = vertices, uv = uvs, colors = colours, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // The leaf as convex pieces: two halves beside the midrib, cut across into short lengths that are nearly flat.
        public static Mesh[] LeafPieces(Mesh leaf, int along, int across, int lengths)
        {
            var vertices = leaf.vertices;
            var normals = leaf.normals;
            var pieces = new List<Mesh>();
            for (var p = 0; p < lengths; p++)
            {
                var from = p * along / lengths;
                var to = (p + 1) * along / lengths;
                for (var side = 0; side < 2; side++)
                {
                    var first = side * across / 2;
                    var points = new List<Vector3>();
                    for (var s = from; s <= to; s++)
                    {
                        for (var a = first; a <= first + across / 2; a++)
                        {
                            var i = s * (across + 1) + a;
                            points.Add(vertices[i]);
                            points.Add(vertices[i] - normals[i] * LeafThickness);
                        }
                    }

                    pieces.Add(Cloud(points));
                }
            }

            return pieces.ToArray();
        }

        // A round stick along a path, as convex lengths of it.
        public static Mesh[] StickPieces(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, int segmentsEach)
        {
            var pieces = new List<Mesh>();
            for (var from = 0; from < path.Count - 1; from += segmentsEach)
            {
                var to = Mathf.Min(path.Count - 1, from + segmentsEach);
                var points = new List<Vector3>();
                for (var i = from; i <= to; i++)
                {
                    var forward = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var across = Vector3.Cross(Mathf.Abs(forward.y) > 0.9f ? Vector3.right : Vector3.up, forward).normalized;
                    var up = Vector3.Cross(forward, across);
                    for (var s = 0; s < sides; s++)
                    {
                        var a = (float)s / sides * Mathf.PI * 2f;
                        points.Add(path[i] + (across * Mathf.Cos(a) + up * Mathf.Sin(a)) * radii[i]);
                    }
                }

                pieces.Add(Cloud(points));
            }

            return pieces.ToArray();
        }

        // A length of dead wood along a path, a little out of round. Its grain is drawn from what each vertex says of
        // its place on the wood, so it runs with the piece however that lies: uv.x is the way round, uv.y the
        // millimetres along, vertex green the radius there, and blue marks a broken end, 1 at its rim and 2 at the pith.
        public static Mesh Log(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, bool brokenEnds, int seed)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            var frameUp = Vector3.up;
            var along = 0f;
            var stride = sides + 1;
            for (var p = 0; p < path.Count; p++)
            {
                if (p > 0) along += Vector3.Distance(path[p], path[p - 1]);
                var forward = (path[Mathf.Min(p + 1, path.Count - 1)] - path[Mathf.Max(p - 1, 0)]).normalized;
                if (Mathf.Abs(Vector3.Dot(forward, frameUp)) > 0.95f) frameUp = Vector3.right;
                var right = Vector3.Cross(frameUp, forward).normalized;
                frameUp = Vector3.Cross(forward, right).normalized;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)(s % sides) / sides * Mathf.PI * 2f;
                    var n = right * Mathf.Cos(a) + frameUp * Mathf.Sin(a);
                    var uneven = 1f + 0.14f * (MeshKit.Noise(new Vector3(Mathf.Cos(a) * 1.1f + seed, Mathf.Sin(a) * 1.1f, along * 0.22f)) - 0.5f);
                    vertices.Add(path[p] + n * (radii[p] * uneven));
                    normals.Add(n);
                    uvs.Add(new Vector2((float)s / sides, along));
                    colours.Add(new Color(0f, radii[p], 0f, 1f));
                }

                if (p == 0) continue;
                for (var s = 0; s < sides; s++)
                {
                    var i = (p - 1) * stride + s;
                    triangles.AddRange(new[] { i, i + 1, i + stride, i + 1, i + stride + 1, i + stride });
                }
            }

            var last = path.Count - 1;
            CloseLog(vertices, normals, uvs, colours, triangles, 0, (path[0] - path[1]).normalized, radii[0], sides, true, brokenEnds, seed);
            CloseLog(vertices, normals, uvs, colours, triangles, last * stride, (path[last] - path[last - 1]).normalized, radii[last], sides, false, brokenEnds, seed + 1);
            var mesh = new Mesh { name = "Log" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The cap of a gilled mushroom, standing on Y with its margin at the height of the origin: a convex top with a low
        // boss at its middle and, turned in under the margin, the hollow the gills hang in. uv.x is the way round, uv.y the
        // way from the middle to the margin, and vertex blue marks the underside.
        public static Mesh MushroomCap(float radius, float height, int sides)
        {
            const int over = 12;
            const int under = 6;
            const float turnsIn = 100f * Mathf.Deg2Rad;
            var profile = new List<Vector2>();
            for (var k = 0; k <= over; k++)
            {
                var t = (float)k / over;
                var angle = t * turnsIn;
                var boss = 0.07f * Mathf.Exp(-t * t * 30f);
                profile.Add(new Vector2(radius * Mathf.Sin(angle), height * ((Mathf.Cos(angle) - Mathf.Cos(turnsIn)) / (1f - Mathf.Cos(turnsIn)) + boss)));
            }

            var margin = profile[over];
            for (var k = 0; k <= under; k++)
            {
                var t = (float)k / under;
                profile.Add(new Vector2(Mathf.Lerp(margin.x, radius * 0.14f, t), margin.y + height * 0.42f * Mathf.Sin(t * Mathf.PI * 0.5f)));
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            var stride = sides + 1;
            for (var k = 0; k < profile.Count; k++)
            {
                // The margin is in the list twice, once for each side of the cap.
                var before = profile[k == over + 1 ? k : Mathf.Max(k - 1, 0)];
                var after = profile[k == over ? k : Mathf.Min(k + 1, profile.Count - 1)];
                var slope = new Vector2(after.x - before.x, after.y - before.y).normalized;
                var underside = k > over;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)(s % sides) / sides * Mathf.PI * 2f;
                    var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    vertices.Add(outward * profile[k].x + Vector3.up * profile[k].y);
                    normals.Add((outward * -slope.y + Vector3.up * slope.x).normalized);
                    uvs.Add(new Vector2((float)s / sides, Mathf.Clamp01(profile[k].x / radius)));
                    colours.Add(new Color(0f, 0f, underside ? 1f : 0f, 1f));
                }

                if (k == 0 || k == over + 1) continue;
                for (var s = 0; s < sides; s++)
                {
                    var i = (k - 1) * stride + s;
                    triangles.AddRange(new[] { i, i + 1, i + stride, i + 1, i + stride + 1, i + stride });
                }
            }

            var mesh = new Mesh { name = "Mushroom cap" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // A sheet that is solid from both sides.
        public static Mesh TwoSided(Mesh sheet)
        {
            var one = sheet.triangles;
            var both = new int[one.Length * 2];
            for (var i = 0; i < one.Length; i += 3)
            {
                both[i] = one[i];
                both[i + 1] = one[i + 1];
                both[i + 2] = one[i + 2];
                both[one.Length + i] = one[i];
                both[one.Length + i + 1] = one[i + 2];
                both[one.Length + i + 2] = one[i + 1];
            }

            var mesh = new Mesh { name = sheet.name + " solid", indexFormat = sheet.indexFormat, vertices = sheet.vertices, triangles = both };
            mesh.RecalculateBounds();
            return mesh;
        }

        // The cut faces of a slab of fruit: two flat discs, slightly uneven, lobed like the fruit they come from.
        public static Mesh SliceFlesh(float radius, float height, int lobes, int seed)
        {
            const int sides = 56;
            var rings = new[] { 0f, 0.18f, 0.38f, 0.58f, 0.78f, 0.93f, 1f };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var top in new[] { true, false })
            {
                var start = vertices.Count;
                foreach (var ring in rings)
                {
                    for (var s = 0; s <= sides; s++)
                    {
                        var a = (float)s / sides * Mathf.PI * 2f;
                        var r = ring * radius * Lobe(a, lobes);
                        var uneven = ring >= 1f ? 0f : (MeshKit.Noise(new Vector3(Mathf.Cos(a) * ring * 2f + seed, Mathf.Sin(a) * ring * 2f, top ? 1f : 4f)) - 0.5f) * height * 0.07f;
                        vertices.Add(new Vector3(Mathf.Cos(a) * r, (top ? height : 0f) + uneven, Mathf.Sin(a) * r));
                        uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a) * ring, 0.5f + 0.5f * Mathf.Sin(a) * ring));
                    }
                }

                for (var ring = 0; ring < rings.Length - 1; ring++)
                {
                    for (var s = 0; s < sides; s++)
                    {
                        var i = start + ring * (sides + 1) + s;
                        var o = i + sides + 1;
                        triangles.AddRange(top ? new[] { i, o + 1, o, i, i + 1, o + 1 } : new[] { i, o, o + 1, i, o + 1, i + 1 });
                    }
                }
            }

            return Finish("Flesh", vertices, uvs, triangles);
        }

        // The skin round it: a band that bulges outward between the two cuts.
        public static Mesh SliceSkin(float radius, float height, int lobes)
        {
            const int sides = 56;
            const int steps = 8;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var k = 0; k <= steps; k++)
            {
                var v = (float)k / steps;
                var bulge = Mathf.Sin(v * Mathf.PI) * height * 0.16f;
                for (var s = 0; s <= sides; s++)
                {
                    var a = (float)s / sides * Mathf.PI * 2f;
                    var r = radius * Lobe(a, lobes) + bulge;
                    vertices.Add(new Vector3(Mathf.Cos(a) * r, v * height, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2((float)s / sides, v));
                }
            }

            for (var k = 0; k < steps; k++)
            {
                for (var s = 0; s < sides; s++)
                {
                    var i = k * (sides + 1) + s;
                    triangles.AddRange(new[] { i, i + sides + 1, i + 1, i + 1, i + sides + 1, i + sides + 2 });
                }
            }

            return Finish("Skin", vertices, uvs, triangles);
        }

        // The whole slab as one convex solid.
        public static Mesh SliceSolid(float radius, float height, int lobes)
        {
            const int sides = 28;
            var points = new List<Vector3>();
            for (var s = 0; s < sides; s++)
            {
                var a = (float)s / sides * Mathf.PI * 2f;
                var r = radius * Lobe(a, lobes);
                points.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                points.Add(new Vector3(Mathf.Cos(a) * (r + height * 0.16f), height * 0.5f, Mathf.Sin(a) * (r + height * 0.16f)));
                points.Add(new Vector3(Mathf.Cos(a) * r, height, Mathf.Sin(a) * r));
            }

            return Cloud(points);
        }

        // The end of a piece of wood. A broken one has a rim of its own and stands out a little and unevenly at the pith;
        // each of its triangles has its own middle vertex, which knows which way round the wood it lies.
        private static void CloseLog(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Color> colours, List<int> triangles,
            int ring, Vector3 outward, float radius, int sides, bool first, bool broken, int seed)
        {
            var centre = Vector3.zero;
            for (var s = 0; s < sides; s++) centre += vertices[ring + s];
            centre /= sides;
            var along = uvs[ring].y;
            var rim = ring;
            if (broken)
            {
                rim = vertices.Count;
                for (var s = 0; s <= sides; s++)
                {
                    vertices.Add(vertices[ring + s]);
                    normals.Add(outward);
                    uvs.Add(uvs[ring + s]);
                    colours.Add(new Color(0f, radius, 1f, 1f));
                }

                centre += outward * (radius * (0.08f + 0.35f * MeshKit.Noise(new Vector3(seed * 3.7f, 0.4f, 1.3f))));
            }

            for (var s = 0; s < sides; s++)
            {
                var middle = vertices.Count;
                vertices.Add(centre);
                normals.Add(outward);
                uvs.Add(new Vector2((s + 0.5f) / sides, along));
                colours.Add(new Color(0f, 0f, broken ? 2f : 0f, 1f));
                triangles.AddRange(first ? new[] { middle, rim + s + 1, rim + s } : new[] { middle, rim + s, rim + s + 1 });
            }
        }

        private static float Lobe(float angle, int lobes) => 1f + (lobes > 0 ? 0.025f * Mathf.Cos(angle * lobes) : 0f);

        // Half-width along the blade, 0 at both ends and 1 at the widest point, with a drawn-out tip.
        private static float Outline(float t, float widest)
        {
            var p = t < widest ? t / widest : 1f - (t - widest) / (1f - widest);
            var edge = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI * 0.5f);
            return Mathf.Max(0.02f, t < widest ? Mathf.Pow(edge, 0.8f) : Mathf.Pow(edge, 1.15f));
        }

        // Points for a convex collider. The engine builds the hull itself; the triangles only have to exist.
        private static Mesh Cloud(List<Vector3> points)
        {
            var triangles = new List<int>();
            for (var i = 0; i + 2 < points.Count; i++) triangles.AddRange(new[] { i, i + 1, i + 2 });
            var mesh = new Mesh { name = "Solid" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Finish(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
