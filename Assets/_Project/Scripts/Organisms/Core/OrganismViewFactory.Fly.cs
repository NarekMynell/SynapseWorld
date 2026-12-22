using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Views;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Core
{
    // Drosophila melanogaster, adult, about 2.7 mm: the parts of a micro-CT scanned animal put together at its own
    // joints, coloured as the wild type is, with the hairs and bristles the scan is too coarse to show.
    // Vertex colour red is dark pigment, green is thin pale cuticle.
    internal sealed partial class OrganismViewFactory
    {
        private static Color Hair => new Color(1f, 0f, 0f, 1f);

        // Where the abdominal segments join, each in the frame of the one before it, and how each is turned.
        private static (string Part, Vector3 At, Quaternion Turn)[] Abdomen => new[]
        {
            ("Abdomen1", new Vector3(0f, 0f, -0.862f), Scan(0.991f, 0f, -0.131f, 0f)),
            ("Abdomen3", new Vector3(0f, 0.04f, -0.326f), Scan(0.999f, 0f, -0.043f, 0f)),
            ("Abdomen4", new Vector3(0f, 0.025f, -0.208f), Scan(0.999f, 0f, 0.043f, 0f)),
            ("Abdomen5", new Vector3(0f, 0.009f, -0.174f), Scan(1f, 0f, 0.009f, 0f)),
            ("Abdomen6", new Vector3(0f, 0.009f, -0.228f), Scan(1f, 0f, 0.009f, 0f)),
        };

        // The large bristles, as they are named in every key to the species: where each stands on the back (across,
        // along) and how long it is. They come in pairs.
        private static (float X, float Z, float Length)[] ThoraxBristles => new[]
        {
            (0.13f, 0.02f, 0.30f), (0.13f, -0.2f, 0.36f), (0.07f, -0.5f, 0.42f), (0.17f, -0.43f, 0.40f), (0.36f, 0.14f, 0.26f),
            (0.36f, -0.04f, 0.28f), (0.32f, -0.2f, 0.32f), (0.27f, -0.33f, 0.34f), (0.29f, 0.24f, 0.22f), (0.22f, 0.34f, 0.18f),
        };

        private static (float X, float Z, float Length)[] HeadBristles => new[]
        {
            (0.14f, 0.28f, 0.18f), (0.15f, 0.21f, 0.2f), (0.16f, 0.13f, 0.22f), (0.12f, 0.07f, 0.26f), (0.2f, 0.07f, 0.24f),
            (0.035f, 0.14f, 0.2f), (0.05f, 0.05f, 0.16f),
        };

        public IOrganismView CreateFly(IFlyPose pose)
        {
            var go = Root("D. melanogaster");
            var body = go.transform;
            var parts = _config.FlyBody;
            Part(body, "Trunk", Shared("fly-trunk", () => BuildTrunk(parts)), _materials.FlyThorax, Vector3.zero, Quaternion.identity);
            var headMesh = Shared("fly-head", () => BuildHead(parts));
            var head = Part(body, "Head", headMesh, _materials.FlyThorax, FlyAnatomy.Neck, Quaternion.identity);
            var eyeCentre = parts.Part("Eye").bounds.center;
            var eye = Shared("fly-eye", () => Centred(parts.Part("Eye"), eyeCentre));
            foreach (var side in new[] { 1f, -1f })
            {
                var mirror = new Vector3(side, 1f, 1f);
                var at = new Vector3(0f, 0.017f, 0.231f) + Vector3.Scale(eyeCentre, mirror);
                Part(head, "Eye", eye, _materials.FlyEye, at, Quaternion.identity).localScale = mirror;
            }

            Part(head, "Ocelli", Shared("fly-ocelli", () => BuildOcelli(headMesh)), _materials.FlyEye, Vector3.zero, Quaternion.identity, false);
            var rostrum = Part(head, "Rostrum", Shared("fly-rostrum", () => Soft(parts.Part("Rostrum"), new Vector3(0f, -0.01f, -0.185f), new Vector3(0.13f, 0.12f, 0.23f))), _materials.FlyThorax, new Vector3(0f, -0.274f, 0.43f), Quaternion.identity);
            var haustellum = Part(rostrum, "Haustellum", Shared("fly-haustellum", () => Soft(parts.Part("Haustellum"), new Vector3(0f, -0.085f, 0.11f), new Vector3(0.085f, 0.075f, 0.18f))), _materials.FlyThorax,
                new Vector3(0f, -0.0196f, -0.371f), Quaternion.identity);

            var hinge = FlyAnatomy.ScanOrigin + new Vector3(0.36f, 0.12f, -0.66f);
            var leftWing = Part(body, "Wing L", Shared("fly-wing-l", () => FlyWing.Build(false)), _materials.Wing, Vector3.Scale(hinge, new Vector3(-1f, 1f, 1f)),
                Quaternion.identity, false);
            var rightWing = Part(body, "Wing R", Shared("fly-wing-r", () => FlyWing.Build(true)), _materials.Wing, hinge, Quaternion.identity, false);

            var legs = Part(body, "Legs", Shared("fly-legs", () => BuildLegs(parts)), _materials.FlyLeg, Vector3.zero, Quaternion.identity).GetComponent<Renderer>();

            var hitbox = go.AddComponent<CapsuleCollider>();
            hitbox.radius = 0.6f;
            hitbox.height = 2.8f;
            hitbox.direction = 2;
            hitbox.center = new Vector3(0f, 0f, -0.35f);
            hitbox.isTrigger = true;
            var view = go.AddComponent<FlyView>();
            view.Bind(pose, legs, leftWing, rightWing, rostrum, haustellum, hitbox);
            return view;
        }

        // Thorax, abdomen and halteres.
        private static Mesh BuildTrunk(BodyMeshes parts)
        {
            var trunk = new MeshAssembly();
            var origin = Matrix4x4.Translate(FlyAnatomy.ScanOrigin);
            trunk.Add(parts.Part("Thorax"), origin, PaintThorax);
            var place = origin;
            foreach (var (name, at, turn) in Abdomen)
            {
                place *= Matrix4x4.TRS(at, turn, Vector3.one);
                var part = parts.Part(name);
                var back = part.bounds.min.z;
                var last = name == "Abdomen6";
                trunk.Add(part, place, (p, n) => PaintAbdomen(p, back, last));
            }

            foreach (var side in new[] { 1f, -1f })
            {
                var haltere = Matrix4x4.TRS(new Vector3(-0.214f, -0.149f, -0.806f), Scan(0.946f, 0.124f, 0.039f, 0.298f), Vector3.one);
                trunk.Add(parts.Part("Haltere"), origin * Matrix4x4.Scale(new Vector3(side, 1f, 1f)) * haltere, (p, n) => new Color(0f, 1f, 0f, 1f));
            }

            var skin = trunk.Build("Skin");
            var down = new HairCoat(520, 0.055f, 0.1f, 0.0042f, 41);
            down.Grow(trunk, skin, (p, n) => p.y > -0.28f || p.z < -0.5f, (p, n) => n * 0.55f + Vector3.back + Vector3.up * 0.1f);
            foreach (var (x, z, length) in ThoraxBristles)
            {
                foreach (var side in new[] { -1f, 1f }) Bristle(trunk, skin, new Vector3(x * side, 2f, z), length, new Vector3(0.12f * side, 0.75f, -0.65f), Vector3.back + Vector3.down * 0.3f);
            }

            skin.SafeDestroy();
            return trunk.Build("Trunk");
        }

        // The back carries a faint darker trident; the flanks and the underside are paler.
        private static Color PaintThorax(Vector3 p, Vector3 n)
        {
            var across = Mathf.Abs(p.x);
            var line = Mathf.Max(Band(across, 0f, 0.035f), Band(across, 0.17f, 0.03f)) * Mathf.InverseLerp(-0.95f, -0.75f, p.z);
            return new Color(0.28f * line * Mathf.Clamp01(n.y * 1.6f) + 0.12f * Band(p.z, -0.72f, 0.03f), Mathf.Clamp01(-n.y * 0.6f), 0f, 1f);
        }

        // Each plate of the back ends in a dark band; the belly is pale and soft.
        private static Color PaintAbdomen(Vector3 p, float back, bool last)
        {
            var dorsal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.14f, 0.02f, p.y));
            var edge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.035f, 0.11f, p.z - back));
            var tip = last ? Mathf.SmoothStep(0f, 0.7f, Mathf.InverseLerp(-0.2f, -0.4f, p.z)) : 0f;
            return new Color(Mathf.Max(edge * dorsal, tip * 0.6f), 1f - dorsal * 0.75f, 0f, 1f);
        }

        // Head capsule with both antennae: pedicel, funiculus and the feathered arista.
        private static Mesh BuildHead(BodyMeshes parts)
        {
            var head = new MeshAssembly();
            head.Add(parts.Part("Head"), Matrix4x4.identity,
                (p, n) => new Color(0.35f * Mathf.Clamp01(n.y) * Mathf.InverseLerp(0.25f, 0.05f, p.z), Mathf.InverseLerp(0.3f, 0.48f, p.z) * 0.5f, 0f, 1f));
            var skin = head.Build("Skin");
            new HairCoat(110, 0.035f, 0.07f, 0.0036f, 17).Grow(head, skin, (p, n) => true, (p, n) => n + Vector3.forward * 0.2f);
            foreach (var (x, z, length) in HeadBristles)
            {
                foreach (var side in new[] { -1f, 1f }) Bristle(head, skin, new Vector3(x * side, 2f, z), length, new Vector3(0.2f * side, 1f, 0.15f), Vector3.back);
            }

            skin.SafeDestroy();
            foreach (var side in new[] { 1f, -1f })
            {
                var pedicel = Matrix4x4.Scale(new Vector3(side, 1f, 1f)) * Matrix4x4.TRS(new Vector3(-0.086f, 0.083f, 0.429f), Scan(0.9623f, 0.2613f, 0.0729f, -0.0194f), Vector3.one);
                var funiculus = pedicel * Matrix4x4.Translate(new Vector3(0.00056f, -0.0441f, 0.051f));
                var arista = funiculus * Matrix4x4.Translate(new Vector3(-0.0539f, -0.0683f, 0.0198f));
                head.Add(parts.Part("Pedicel"), pedicel, (p, n) => new Color(0.05f, 0.2f, 0f, 1f));
                head.Add(parts.Part("Funiculus"), funiculus, (p, n) => new Color(0.22f, 0f, 0f, 1f));
                head.Add(parts.Part("Arista"), arista, (p, n) => new Color(0.8f, 0f, 0f, 1f));
            }

            return head.Build("Head");
        }

        private static Mesh BuildOcelli(Mesh head)
        {
            var ocellus = MeshKit.Ellipsoid(Vector3.one * 0.022f, 10, 8);
            var ocelli = new MeshAssembly();
            foreach (var p in new[] { new Vector2(0f, 0.13f), new Vector2(-0.045f, 0.07f), new Vector2(0.045f, 0.07f) })
            {
                if (Surface(head, new Vector3(p.x, 1f, p.y), Vector3.down, out var on)) ocelli.Add(ocellus, Matrix4x4.Translate(on));
            }

            ocellus.SafeDestroy();
            return ocelli.Build("Ocelli");
        }

        // All six legs in one mesh, each segment in its own frame; the view says where the segments are.
        private static Mesh BuildLegs(BodyMeshes parts)
        {
            var kinds = new[] { ("Coxa", 0f), ("Femur", 0.12f), ("Tibia", 0.15f), ("Tarsus", 0.45f) };
            var segments = new CombineInstance[FlyAnatomy.LegSegments];
            var vertices = 0;
            for (var i = 0; i < segments.Length; i++)
            {
                var (name, darkness) = kinds[i / 6];
                var leg = i % 6;
                segments[i].mesh = BuildLegPart(parts.Part(name + "FMH"[leg % 3]), leg >= 3, darkness);
                vertices += segments[i].mesh.vertexCount;
            }

            var legs = new Mesh { name = "Legs", indexFormat = vertices > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            legs.CombineMeshes(segments, true, false);
            var colours = legs.colors;
            var vertex = 0;
            for (var i = 0; i < segments.Length; i++)
            {
                for (var last = vertex + segments[i].mesh.vertexCount; vertex < last; vertex++) colours[vertex].b = i / 255f;
                segments[i].mesh.SafeDestroy();
            }

            legs.colors = colours;
            // However the fly stands, its feet are within reach of its middle.
            legs.bounds = new Bounds(Vector3.zero, Vector3.one * 5.6f);
            return legs;
        }

        // Darker toward the foot, with a dark ring at the lower joint.
        private static Mesh BuildLegPart(Mesh part, bool right, float darkness)
        {
            var leg = new MeshAssembly();
            var bottom = part.bounds.min.y;
            leg.Add(part, Matrix4x4.Scale(new Vector3(right ? -1f : 1f, 1f, 1f)), (p, n) => new Color(darkness * Mathf.Clamp01(p.y / bottom) + 0.1f * Band(p.y, bottom, 0.04f), 0.35f, 0f, 1f));
            var skin = leg.Build("Skin");
            new HairCoat(Mathf.RoundToInt(-bottom * 60f), 0.03f, 0.06f, 0.0028f, part.vertexCount).Grow(leg, skin, (p, n) => p.y < -0.04f, (p, n) => n * 0.8f + Vector3.down);
            skin.SafeDestroy();
            return leg.Build(part.name);
        }

        // A piece of the proboscis. The scan is of a dried animal with the proboscis folded away, and of the soft skin that
        // joins its pieces only shreds are left: the flesh inside is put back, or they would hang in the air when it is out.
        private static Mesh Soft(Mesh part, Vector3 middle, Vector3 flesh)
        {
            var inside = MeshKit.Ellipsoid(flesh, 18, 14);
            Color Pale(Vector3 p, Vector3 n) => new Color(0f, 0.7f, 0f, 1f);
            var piece = new MeshAssembly().Add(part, Matrix4x4.identity, Pale).Add(inside, Matrix4x4.Translate(middle), Pale).Build(part.name);
            inside.SafeDestroy();
            return piece;
        }

        private static Mesh Centred(Mesh part, Vector3 centre) => new MeshAssembly().Add(part, Matrix4x4.Translate(-centre), (p, n) => new Color(0f, 0f, 0f, 1f)).Build(part.name);

        private static void Bristle(MeshAssembly onto, Mesh skin, Vector3 above, float length, Vector3 direction, Vector3 droop)
        {
            if (Surface(skin, above, Vector3.down, out var root)) onto.AddHair(root + Vector3.down * 0.01f, direction.normalized, droop, length, 0.0095f, Hair);
        }

        // Where a ray first meets a mesh. Only used while the bodies are built.
        private static bool Surface(Mesh mesh, Vector3 from, Vector3 direction, out Vector3 point)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var nearest = float.MaxValue;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var ab = vertices[triangles[i + 1]] - a;
                var ac = vertices[triangles[i + 2]] - a;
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

            point = nearest < float.MaxValue ? from + direction * nearest : from;
            return nearest < float.MaxValue;
        }

        private static float Band(float x, float middle, float width) => Mathf.Exp(-(x - middle) * (x - middle) / (2f * width * width));

        // A rotation of the scan (w, then about forward, left, up) in this frame, whose axes are right, up, forward.
        private static Quaternion Scan(float w, float forward, float left, float up) => new Quaternion(left, -up, -forward, w).normalized;

        // Small hairs, strewn evenly over the part of a skin that has them.
        private readonly struct HairCoat
        {
            private readonly int _count;
            private readonly float _shortest, _longest, _thickness;
            private readonly int _seed;

            public HairCoat(int count, float shortest, float longest, float thickness, int seed)
            {
                _count = count;
                _shortest = shortest;
                _longest = longest;
                _thickness = thickness;
                _seed = seed;
            }

            public void Grow(MeshAssembly onto, Mesh skin, System.Func<Vector3, Vector3, bool> grows, System.Func<Vector3, Vector3, Vector3> lies)
            {
                var random = new System.Random(_seed);
                var vertices = skin.vertices;
                var normals = skin.normals;
                var triangles = skin.triangles;
                var upTo = new List<float>(triangles.Length / 3);
                var total = 0f;
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    var a = vertices[triangles[i]];
                    total += Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude * 0.5f;
                    upTo.Add(total);
                }

                for (var made = 0; made < _count; made++)
                {
                    var index = upTo.BinarySearch((float)random.NextDouble() * total);
                    var t = Mathf.Clamp(index < 0 ? ~index : index, 0, upTo.Count - 1) * 3;
                    var u = Mathf.Sqrt((float)random.NextDouble());
                    var v = (float)random.NextDouble();
                    float a = 1f - u, b = u * (1f - v), c = u * v;
                    var p = vertices[triangles[t]] * a + vertices[triangles[t + 1]] * b + vertices[triangles[t + 2]] * c;
                    var n = (normals[triangles[t]] * a + normals[triangles[t + 1]] * b + normals[triangles[t + 2]] * c).normalized;
                    if (!grows(p, n)) continue;
                    var along = lies(p, n).normalized;
                    if (Vector3.Dot(along, n) < 0.15f) along = (along + n * 0.5f).normalized;
                    onto.AddHair(p - n * 0.004f, along, Vector3.down * 0.2f, Mathf.Lerp(_shortest, _longest, (float)random.NextDouble()), _thickness, Hair);
                }
            }
        }
    }
}
