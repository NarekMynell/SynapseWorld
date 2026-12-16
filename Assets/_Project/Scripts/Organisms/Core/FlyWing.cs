using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // The wing of Drosophila melanogaster: its outline, and the longitudinal veins L1 to L5 with the two cross-veins,
    // which are the same in every fly and drawn here from the published map. Lengths are shares of the wing's length;
    // x runs from the hinge to the tip, y from the trailing to the leading edge.
    internal static class FlyWing
    {
        private const float Length = 2.35f;
        private const float Low = -0.32f;
        private const float High = 0.19f;

        private static Vector2[] Leading => new[]
        {
            new Vector2(0f, 0.01f), new Vector2(0.06f, 0.05f), new Vector2(0.18f, 0.1f), new Vector2(0.35f, 0.143f), new Vector2(0.52f, 0.163f),
            new Vector2(0.68f, 0.158f), new Vector2(0.82f, 0.123f), new Vector2(0.92f, 0.07f), new Vector2(0.98f, 0.005f), new Vector2(1f, -0.05f),
        };

        private static Vector2[] Trailing => new[]
        {
            new Vector2(0f, -0.01f), new Vector2(0.05f, -0.07f), new Vector2(0.12f, -0.17f), new Vector2(0.17f, -0.165f), new Vector2(0.25f, -0.235f),
            new Vector2(0.4f, -0.29f), new Vector2(0.56f, -0.3f), new Vector2(0.72f, -0.275f), new Vector2(0.86f, -0.215f), new Vector2(0.96f, -0.13f),
            new Vector2(1f, -0.05f),
        };

        private static (Vector2[] Path, float Width)[] Veins => new[]
        {
            (Leading, 0.0085f),
            (new[] { new Vector2(0.02f, 0.01f), new Vector2(0.12f, 0.05f), new Vector2(0.25f, 0.094f), new Vector2(0.4f, 0.148f) }, 0.0055f),
            (new[] { new Vector2(0.1f, 0.028f), new Vector2(0.3f, 0.087f), new Vector2(0.5f, 0.122f), new Vector2(0.68f, 0.134f), new Vector2(0.82f, 0.123f) }, 0.0045f),
            (new[] { new Vector2(0.06f, 0.015f), new Vector2(0.2f, 0.037f), new Vector2(0.4f, 0.053f), new Vector2(0.62f, 0.052f), new Vector2(0.82f, 0.026f), new Vector2(0.982f, 0f) }, 0.005f),
            (new[] { new Vector2(0.05f, 0.002f), new Vector2(0.2f, -0.008f), new Vector2(0.36f, -0.03f), new Vector2(0.55f, -0.062f), new Vector2(0.75f, -0.076f), new Vector2(0.993f, -0.075f) }, 0.0045f),
            (new[] { new Vector2(0.06f, -0.01f), new Vector2(0.18f, -0.055f), new Vector2(0.34f, -0.135f), new Vector2(0.5f, -0.215f), new Vector2(0.63f, -0.287f) }, 0.0045f),
            (new[] { new Vector2(0.4f, 0.053f), new Vector2(0.405f, -0.036f) }, 0.004f),
            (new[] { new Vector2(0.585f, -0.066f), new Vector2(0.565f, -0.25f) }, 0.004f),
            (new[] { new Vector2(0.07f, -0.02f), new Vector2(0.15f, -0.085f), new Vector2(0.22f, -0.15f) }, 0.0035f),
        };

        // A sheet along +Z from the hinge, with the leading edge toward +X (toward -X for the mirrored one), slightly
        // cambered as a real wing is.
        public static Mesh Build(bool mirrored)
        {
            const int along = 26;
            const int across = 10;
            var leading = Leading;
            var trailing = Trailing;
            var side = mirrored ? -1f : 1f;
            var vertices = new Vector3[(along + 1) * (across + 1)];
            var uvs = new Vector2[vertices.Length];
            for (var i = 0; i <= along; i++)
            {
                var x = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * Mathf.Pow((float)i / along, 0.9f));
                var top = At(leading, x);
                var bottom = At(trailing, x);
                for (var k = 0; k <= across; k++)
                {
                    var t = (float)k / across;
                    var y = Mathf.Lerp(bottom, top, t);
                    var arch = 0.028f * (1f - (2f * t - 1f) * (2f * t - 1f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, x * 1.1f));
                    vertices[i * (across + 1) + k] = new Vector3(y * side, arch - 0.02f * x * x, x) * Length;
                    uvs[i * (across + 1) + k] = new Vector2(x, Mathf.InverseLerp(Low, High, y));
                }
            }

            var triangles = new List<int>();
            for (var i = 0; i < along; i++)
            {
                for (var k = 0; k < across; k++)
                {
                    var a = i * (across + 1) + k;
                    var b = a + across + 1;
                    triangles.AddRange(mirrored ? new[] { a, a + 1, b, a + 1, b + 1, b } : new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }

            var mesh = new Mesh { name = "Wing", vertices = vertices, uv = uvs };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Red: how much vein covers a spot. Green: how thick the membrane is there, which sets its interference colour.
        public static Texture2D Map()
        {
            const int width = 768;
            const int height = 384;
            var veins = Veins;
            var pixels = new Color32[width * height];
            for (var py = 0; py < height; py++)
            {
                for (var px = 0; px < width; px++)
                {
                    var p = new Vector2((px + 0.5f) / width, Mathf.Lerp(Low, High, (py + 0.5f) / height));
                    var vein = 0f;
                    var nearest = 1f;
                    foreach (var (path, thickness) in veins)
                    {
                        var d = Distance(path, p);
                        vein = Mathf.Max(vein, Mathf.InverseLerp(thickness * 1.5f, thickness * 0.6f, d));
                        nearest = Mathf.Min(nearest, d);
                    }

                    var film = Mathf.Clamp01(0.35f + 0.4f * Mathf.PerlinNoise(p.x * 5f, p.y * 9f + 3f) + nearest * 2.2f - p.x * 0.25f);
                    pixels[py * width + px] = new Color32((byte)(vein * 255f), (byte)(film * 255f), 0, 255);
                }
            }

            var map = new Texture2D(width, height, TextureFormat.RGBA32, true, true) { name = "Wing veins", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            map.SetPixels32(pixels);
            map.Apply(true, true);
            return map;
        }

        private static float At(Vector2[] edge, float x)
        {
            for (var i = 1; i < edge.Length; i++)
            {
                if (x <= edge[i].x) return Mathf.Lerp(edge[i - 1].y, edge[i].y, Mathf.InverseLerp(edge[i - 1].x, edge[i].x, x));
            }

            return edge[edge.Length - 1].y;
        }

        private static float Distance(Vector2[] path, Vector2 p)
        {
            var best = float.MaxValue;
            for (var i = 1; i < path.Length; i++)
            {
                var a = path[i - 1];
                var ab = path[i] - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                best = Mathf.Min(best, (p - a - ab * t).sqrMagnitude);
            }

            return Mathf.Sqrt(best);
        }
    }
}
