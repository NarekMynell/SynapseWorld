using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Platynereis;
using SynapseWorld.Organisms.Views;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // The two marine larvae. Both are clear animals: what one sees of them is mostly what is inside, so the organs are
    // solid bodies of their own under a translucent skin.
    internal sealed partial class OrganismViewFactory
    {
        // ---- Ciona intestinalis, swimming larva, 1.1 mm -------------------------------------------------------------
        // Proportions after Katz (1983) and Hotta et al. (2020): a trunk of 0.3 mm, oval, taller than wide, with three
        // adhesive papillae in front and the otolith and ocellus showing as two black spots; a tail of 0.8 mm with the
        // notochord, a single file of forty cells, along its middle and three rows of muscle cells on either flank; and
        // over everything the tunic, drawn out into a clear fin above and below the tail.

        private static LoftSection[] CionaTrunk => new[]
        {
            new LoftSection(0.02f, 0.016f, 0.020f, 0.022f), new LoftSection(0.045f, 0.030f, 0.036f, 0.036f), new LoftSection(0.085f, 0.050f, 0.060f, 0.056f),
            new LoftSection(0.135f, 0.063f, 0.075f, 0.068f), new LoftSection(0.19f, 0.068f, 0.079f, 0.071f), new LoftSection(0.245f, 0.063f, 0.070f, 0.066f),
            new LoftSection(0.295f, 0.048f, 0.052f, 0.052f), new LoftSection(0.33f, 0.029f, 0.032f, 0.034f), new LoftSection(0.348f, 0.012f, 0.014f, 0.016f), new LoftSection(0.353f, 0.002f, 0.002f, 0.002f),
        };

        private static LoftSection[] CionaTrunkTunic => new[]
        {
            new LoftSection(0.018f, 0.002f, 0.004f, 0.004f), new LoftSection(0.026f, 0.022f, 0.044f, 0.044f), new LoftSection(0.055f, 0.046f, 0.062f, 0.060f), new LoftSection(0.12f, 0.071f, 0.086f, 0.080f),
            new LoftSection(0.19f, 0.078f, 0.090f, 0.082f), new LoftSection(0.26f, 0.069f, 0.078f, 0.074f), new LoftSection(0.32f, 0.044f, 0.048f, 0.050f),
            new LoftSection(0.352f, 0.022f, 0.024f, 0.026f), new LoftSection(0.362f, 0.003f, 0.003f, 0.003f),
        };

        public IOrganismView CreateCiona(ICionaPose pose)
        {
            var go = Root("C. intestinalis");
            var body = go.transform;
            var gut = Shared("ciona-endoderm", () => MeshKit.Loft(MeshKit.Smooth(new[]
            {
                new LoftSection(0.05f, 0.008f, 0.004f, 0.018f), new LoftSection(0.09f, 0.034f, 0.016f, 0.040f), new LoftSection(0.15f, 0.048f, 0.022f, 0.054f),
                new LoftSection(0.22f, 0.048f, 0.024f, 0.054f), new LoftSection(0.28f, 0.036f, 0.028f, 0.040f), new LoftSection(0.32f, 0.016f, 0.014f, 0.018f), new LoftSection(0.33f, 0.002f, 0.002f, 0.002f),
            }, 26), 20));
            Part(body, "Endoderm", gut, _materials.Yolk, Vector3.zero, Quaternion.identity, false);
            // The brain is a clear vesicle under the back. What shows of it are two black spots: the pigment cup of the
            // ocellus in its right wall, and the otolith, the larva's plumb bob, on its floor.
            Part(body, "Ocellus", Shared("ciona-ocellus", () => MeshKit.Ellipsoid(new Vector3(0.0075f, 0.0115f, 0.0095f), 16, 12)), _materials.Pigment, new Vector3(0.024f, 0.047f, 0.180f), Quaternion.Euler(0f, 0f, -25f));
            Part(body, "Otolith", Shared("ciona-otolith", () => MeshKit.Ellipsoid(Vector3.one * 0.0085f, 16, 12)), _materials.Pigment, new Vector3(-0.004f, 0.042f, 0.222f), Quaternion.identity);

            var trunk = Shared("ciona-trunk", () => Interior(MeshKit.Loft(MeshKit.Smooth(CionaTrunk, 40), 32), 0.35f));
            var front = Part(body, "Trunk", trunk, _materials.Larva, Vector3.zero, Quaternion.identity, true).GetComponent<Renderer>();
            var papilla = Shared("ciona-papilla", () => MeshKit.Loft(MeshKit.Smooth(new[]
            {
                new LoftSection(-0.012f, 0.010f, 0.010f, 0.010f), new LoftSection(0.008f, 0.0075f, 0.0075f, 0.0075f), new LoftSection(0.022f, 0.0085f, 0.0085f, 0.0085f),
                new LoftSection(0.030f, 0.005f, 0.005f, 0.005f), new LoftSection(0.033f, 0.0008f, 0.0008f, 0.0008f),
            }, 14), 14));
            foreach (var p in new[] { new Vector3(-0.019f, 0.013f, 0.339f), new Vector3(0.019f, 0.013f, 0.339f), new Vector3(0f, -0.022f, 0.339f) })
            {
                Part(body, "Papilla", papilla, _materials.Larva, p, Quaternion.LookRotation(new Vector3(p.x * 14f, p.y * 14f, 1f)), false);
            }

            var core = Shared("ciona-tail-core", () => OfTail(BuildCionaTailCore()));
            var skin = Shared("ciona-tail", () => OfTail(MeshKit.Loft(MeshKit.Smooth(new[]
            {
                new LoftSection(-0.795f, 0.002f, 0.002f, 0.002f), new LoftSection(-0.76f, 0.007f, 0.008f, 0.008f), new LoftSection(-0.55f, 0.014f, 0.016f, 0.016f),
                new LoftSection(-0.3f, 0.019f, 0.022f, 0.022f), new LoftSection(-0.08f, 0.023f, 0.028f, 0.028f), new LoftSection(0.03f, 0.024f, 0.030f, 0.030f), new LoftSection(0.06f, 0.016f, 0.020f, 0.020f),
            }, 46), 16)));
            var fin = Shared("ciona-fin", () => OfTail(BuildCionaFin()));
            var tail = new[]
            {
                Part(body, "Tail core", core, _materials.Notochord, Vector3.zero, Quaternion.identity, false).GetComponent<Renderer>(),
                Part(body, "Tail", skin, _materials.Larva, Vector3.zero, Quaternion.identity, true).GetComponent<Renderer>(),
                Part(body, "Fin", fin, _materials.Tunic, Vector3.zero, Quaternion.identity, false).GetComponent<Renderer>(),
            };
            Part(body, "Trunk tunic", Shared("ciona-tunic", () => MeshKit.Loft(MeshKit.Smooth(CionaTrunkTunic, 34), 32)), _materials.Tunic, Vector3.zero, Quaternion.identity, false);

            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.radius = 0.5f;
            hitbox.center = new Vector3(0f, 0f, -0.15f);
            hitbox.isTrigger = true;
            var view = go.AddComponent<CionaView>();
            view.Bind(pose, tail, hitbox);
            DrawOutlineFromAfar(go, new Vector3(0f, 0f, -0.2f), 1.16f, 0.05f, front, tail[1]);
            return view;
        }

        // From across the tank a larva is a few pixels long, and what is inside it or on it is less than one: there only
        // its outline is drawn. Whole is the share of the height of the picture it has to cover to be drawn in full.
        private static void DrawOutlineFromAfar(GameObject animal, Vector3 middle, float length, float whole, params Renderer[] outline)
        {
            var group = animal.AddComponent<LODGroup>();
            // The quality level multiplies the size that is compared; the share meant here is of the picture itself.
            group.SetLODs(new[] { new LOD(whole * QualitySettings.lodBias, animal.GetComponentsInChildren<Renderer>()), new LOD(0f, outline) });
            group.localReferencePoint = middle;
            group.size = length;
        }

        // The shader bends the tail; wherever that puts it, it is within its own length of the root.
        private static Mesh OfTail(Mesh mesh)
        {
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f, 0.2f, 2f));
            return mesh;
        }

        // The notochord, a file of disc-shaped cells, with the muscle of the two flanks beside it.
        private static Mesh BuildCionaTailCore()
        {
            var parts = new List<Mesh>();
            var places = new List<Matrix4x4>();
            var sections = new List<LoftSection>();
            const int cells = 40;
            for (var i = 0; i <= cells * 4; i++)
            {
                var t = (float)i / (cells * 4);
                var size = Mathf.Lerp(0.0048f, 0.0125f, Mathf.Sqrt(Mathf.Clamp01(t * 1.15f)));
                // Each cell bulges a little between its neighbours.
                var r = size * (0.82f + 0.18f * Mathf.Abs(Mathf.Sin(t * cells * Mathf.PI)));
                sections.Add(new LoftSection(Mathf.Lerp(-0.765f, 0.045f, t), r, r, r));
            }

            parts.Add(MeshKit.Loft(sections, 12));
            places.Add(Matrix4x4.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var row in new[] { -1f, 0f, 1f })
                {
                    var strip = MeshKit.Loft(MeshKit.Smooth(new[]
                    {
                        new LoftSection(-0.62f, 0.0006f, 0.001f, 0.001f), new LoftSection(-0.5f, 0.0016f, 0.0046f, 0.0046f), new LoftSection(-0.25f, 0.0024f, 0.0072f, 0.0072f),
                        new LoftSection(0.0f, 0.003f, 0.0086f, 0.0086f), new LoftSection(0.04f, 0.001f, 0.003f, 0.003f),
                    }, 20), 8);
                    parts.Add(strip);
                    places.Add(Matrix4x4.Translate(new Vector3(0.0148f * side, 0.0118f * row, 0f)));
                }
            }

            var core = MeshKit.Combine(parts, places, "Ciona tail core");
            foreach (var part in parts) part.SafeDestroy();
            return core;
        }

        // The fin is a blade in the midplane: seen from the side it is tall, from above a line.
        private static Mesh BuildCionaFin()
        {
            var fin = MeshKit.Loft(MeshKit.Smooth(new[]
            {
                new LoftSection(-0.9f, 0.0008f, 0.004f, 0.004f), new LoftSection(-0.875f, 0.0022f, 0.026f, 0.026f), new LoftSection(-0.8f, 0.0045f, 0.047f, 0.047f), new LoftSection(-0.6f, 0.0095f, 0.056f, 0.056f),
                new LoftSection(-0.35f, 0.0155f, 0.058f, 0.058f), new LoftSection(-0.12f, 0.021f, 0.055f, 0.055f), new LoftSection(0.0f, 0.024f, 0.052f, 0.052f), new LoftSection(0.028f, 0.020f, 0.040f, 0.040f), new LoftSection(0.04f, 0.002f, 0.004f, 0.004f),
            }, 48), 20);
            fin.name = "Ciona fin";
            return fin;
        }

        // ---- Platynereis dumerilii, three-day nectochaete, 0.19 mm ----------------------------------------------------
        // The outline, the ciliated cells, the eyes and the segments are measured in the electron-microscopy volume the
        // connectome comes from (Verasztó et al. 2025), with the bend of the fixed specimen taken out.

        private static LoftSection[] PlatynereisBody => new[]
        {
            new LoftSection(-0.109f, 0.002f, 0.002f, 0.002f, 0.004f), new LoftSection(-0.103f, 0.015f, 0.013f, 0.013f, 0.004f), new LoftSection(-0.092f, 0.027f, 0.024f, 0.024f, 0.005f),
            new LoftSection(-0.078f, 0.038f, 0.034f, 0.032f, 0.006f), new LoftSection(-0.066f, 0.040f, 0.037f, 0.035f, 0.008f), new LoftSection(-0.058f, 0.044f, 0.040f, 0.036f, 0.009f),
            new LoftSection(-0.048f, 0.043f, 0.040f, 0.036f, 0.010f), new LoftSection(-0.039f, 0.050f, 0.043f, 0.038f, 0.011f), new LoftSection(-0.029f, 0.047f, 0.042f, 0.037f, 0.012f),
            new LoftSection(-0.019f, 0.052f, 0.044f, 0.039f, 0.013f), new LoftSection(-0.010f, 0.048f, 0.043f, 0.037f, 0.014f), new LoftSection(-0.002f, 0.052f, 0.045f, 0.039f, 0.014f),
            new LoftSection(0.008f, 0.050f, 0.046f, 0.041f, 0.015f), new LoftSection(0.018f, 0.052f, 0.049f, 0.044f, 0.017f), new LoftSection(0.028f, 0.058f, 0.056f, 0.052f, 0.019f),
            new LoftSection(0.038f, 0.068f, 0.070f, 0.062f, 0.020f), new LoftSection(0.048f, 0.066f, 0.073f, 0.060f, 0.021f), new LoftSection(0.060f, 0.057f, 0.061f, 0.050f, 0.022f),
            new LoftSection(0.072f, 0.040f, 0.039f, 0.034f, 0.023f), new LoftSection(0.081f, 0.022f, 0.021f, 0.019f, 0.024f), new LoftSection(0.086f, 0.002f, 0.002f, 0.002f, 0.024f),
        };

        // Where the cells of each ciliary band stand: the angle round the body, counter-clockwise from its right side,
        // and the place along it in micrometres.
        private static (float Lift, float Length, float Fringe, Vector2[] Cells)[] PlatynereisBands => new[]
        {
            (0.020f, 0.026f, 15f, Cells(-173, 47, -170, 40, -143, 35, -139, 40, -109, 39, -106, 48, -89, 48, -76, 35, -59, 36, -54, 31, -23, 39, -15, 44, -5, 41, -1, 35, 47, 33, 58, 38, 78, 32, 95, 51, 102, 40, 128, 38, 138, 43, 155, 46, 157, 36)),
            (0.018f, 0.016f, 11f, Cells(-155, 20, -141, 23, -131, 19, -80, 17, -72, 19, -58, 19, -46, 20, -45, 24)),
            (0.024f, 0.014f, 11f, Cells(-9, 53, 0, 58, 17, 69, 30, 72, 136, 74, 151, 71, 166, 61, 174, 58)),
            (0.014f, 0.016f, 10f, Cells(-149, -3, -138, -4, -60, -8, -49, -6, 23, 6, 35, 1, 132, -3, 150, -7)),
            (0.011f, 0.016f, 9f, Cells(-149, -43, -137, -43, -127, -43, -119, -43, -79, -39, -67, -39, -56, -37, -47, -40, 34, -37, 50, -35, 73, -38, 105, -39, 121, -39, 139, -41)),
            (0.006f, 0.018f, 12f, Cells(-129, -87, -125, -83, -116, -82, -71, -71, -65, -69, -58, -74, 22, -82, 44, -79, 66, -82, 90, -83, 105, -85, 131, -87)),
        };

        public IOrganismView CreatePlatynereis(IPlatynereisPose pose)
        {
            var go = Root("P. dumerilii");
            var body = go.transform;
            var gut = Shared("platy-gut", () => MeshKit.Loft(MeshKit.Smooth(new[]
            {
                new LoftSection(-0.088f, 0.003f, 0.003f, 0.003f, 0.006f), new LoftSection(-0.07f, 0.016f, 0.015f, 0.015f, 0.010f), new LoftSection(-0.045f, 0.025f, 0.024f, 0.020f, 0.015f),
                new LoftSection(-0.015f, 0.029f, 0.028f, 0.022f, 0.018f), new LoftSection(0.012f, 0.026f, 0.025f, 0.021f, 0.020f), new LoftSection(0.028f, 0.012f, 0.012f, 0.012f, 0.018f), new LoftSection(0.034f, 0.002f, 0.002f, 0.002f, 0.016f),
            }, 24), 18));
            Part(body, "Gut", gut, _materials.Yolk, Vector3.zero, Quaternion.identity, false);
            // The yolk of the egg ends up as four large oil droplets, which stay until the animal starts to feed.
            var droplet = Shared("platy-droplet", () => MeshKit.Ellipsoid(Vector3.one * 0.0135f, 20, 14));
            foreach (var p in new[] { new Vector3(-0.013f, 0.032f, 0.004f), new Vector3(0.014f, 0.031f, 0.001f), new Vector3(-0.012f, 0.029f, -0.025f), new Vector3(0.013f, 0.030f, -0.028f) })
            {
                Part(body, "Oil droplet", droplet, _materials.Lipid, p, Quaternion.identity, false);
            }

            // Two pairs of adult eyes on the back of the head, and the pair of larval eyespots at its sides.
            var eye = Shared("platy-eye", () => MeshKit.Ellipsoid(new Vector3(0.0062f, 0.0045f, 0.0062f), 14, 10));
            var eyespot = Shared("platy-eyespot", () => MeshKit.Ellipsoid(Vector3.one * 0.0026f, 10, 8));
            foreach (var side in new[] { -1f, 1f })
            {
                Part(body, "Eye", eye, _materials.Eyecup, new Vector3(0.037f * side, 0.054f, 0.061f), Quaternion.Euler(0f, 0f, -38f * side));
                Part(body, "Eye", eye, _materials.Eyecup, new Vector3(0.031f * side, 0.068f, 0.045f), Quaternion.Euler(0f, 0f, -28f * side));
                Part(body, "Eyespot", eyespot, _materials.Eyecup, new Vector3(0.049f * side, 0.016f, 0.059f), Quaternion.identity);
            }

            var skin = Part(body, "Body", Shared("platy-body", BuildPlatynereisSkin), _materials.AnnelidSkin, Vector3.zero, Quaternion.identity, true);
            var cilia = Part(body, "Cilia", Shared("platy-cilia", BuildPlatynereisCilia), _materials.Cilia, Vector3.zero, Quaternion.identity, false);

            // Each segment carries a pair of parapodia, and each parapodium an upper and a lower fan of bristles.
            var fan = Shared("platy-chaetae", BuildChaetae);
            var chaetae = new List<Transform>();
            foreach (var (z, y, reach) in new[] { (0.006f, 0.017f, 0.058f), (-0.021f, 0.015f, 0.060f), (-0.058f, 0.012f, 0.052f) })
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    foreach (var up in new[] { 1f, -1f })
                    {
                        var out1 = new Vector3(side, 0.28f * up, -0.42f).normalized;
                        chaetae.Add(Part(body, "Chaetae", fan, _materials.Chaeta, new Vector3(reach * side, y + 0.010f * up, z), Quaternion.LookRotation(out1, Vector3.up), false));
                    }
                }
            }

            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.radius = 0.16f;
            hitbox.isTrigger = true;
            var view = go.AddComponent<PlatynereisView>();
            view.Bind(pose, cilia.GetComponent<MeshRenderer>(), chaetae.ToArray(), hitbox);
            skin.SetAsLastSibling();
            DrawOutlineFromAfar(go, Vector3.zero, 0.3f, 0.02f, skin.GetComponent<Renderer>());
            return view;
        }

        // The measured outline, with the parapodia growing out of its flanks.
        private static Mesh BuildPlatynereisSkin()
        {
            var mesh = MeshKit.Loft(MeshKit.Smooth(PlatynereisBody, 84), 48);
            var vertices = mesh.vertices;
            var colours = new Color[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                var lobe = 0f;
                foreach (var (z, y) in new[] { (0.006f, 0.017f), (-0.021f, 0.015f), (-0.058f, 0.012f) })
                {
                    foreach (var up in new[] { 1f, -1f })
                    {
                        var dz = (v.z - z) / 0.0075f;
                        var dy = (v.y - y - 0.010f * up) / 0.0095f;
                        lobe = Mathf.Max(lobe, Mathf.Exp(-0.5f * (dz * dz + dy * dy)) * Mathf.InverseLerp(0.015f, 0.035f, Mathf.Abs(v.x)));
                    }
                }

                v.x += Mathf.Sign(v.x) * lobe * 0.017f;
                vertices[i] = v;
                var band = 0f;
                foreach (var z in new[] { 0.040f, -0.003f, -0.040f, -0.079f }) band = Mathf.Max(band, Mathf.Exp(-Mathf.Pow((v.z - z) / 0.0045f, 2f)));
                colours[i] = new Color(0f, band, 0.25f * (1f - lobe), 1f);
            }

            mesh.vertices = vertices;
            mesh.colors = colours;
            mesh.RecalculateNormals();
            SealSeam(mesh, 48);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Cilia in rows over the cells that carry them. Red runs from the root to the tip, green is the place round the
        // body, from which the shader takes the phase of the beat.
        private static Mesh BuildPlatynereisCilia()
        {
            var cilia = new MeshAssembly();
            var body = MeshKit.Loft(MeshKit.Smooth(PlatynereisBody, 84), 48);
            var skin = new RayTarget(body);
            var random = new System.Random(5);
            foreach (var (lift, length, fringe, cells) in PlatynereisBands)
            {
                foreach (var cell in cells)
                {
                    const int rows = 14;
                    for (var k = 0; k < rows; k++)
                    {
                        var angle = (cell.x + (k / (rows - 1f) - 0.5f) * fringe) * Mathf.Deg2Rad;
                        var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                        var z = cell.y + ((float)random.NextDouble() - 0.5f) * 0.004f;
                        if (!skin.TryHit(new Vector3(0f, lift, z) + outward * 0.2f, -outward, out var root)) continue;
                        cilia.AddHair(root - outward * 0.001f, (outward + Vector3.back * 0.5f).normalized, Vector3.back, length, 0.00055f, new Color(0f, Mathf.Repeat(angle / (Mathf.PI * 2f), 1f), 0f, 1f));
                    }
                }
            }

            body.SafeDestroy();
            var mesh = cilia.Build("Cilia");
            // Seven vertices to a hair: three at the root, three half-way, one at the tip.
            var colours = mesh.colors;
            for (var i = 0; i < colours.Length; i++) colours[i].r = i % 7 < 3 ? 0f : i % 7 < 6 ? 0.55f : 1f;
            mesh.colors = colours;
            return mesh;
        }

        // A fan of jointed bristles, along +Z.
        private static Mesh BuildChaetae()
        {
            var fan = new MeshAssembly();
            for (var i = 0; i < 8; i++)
            {
                var spread = (i - 3.5f) / 3.5f;
                var direction = new Vector3(0.10f * Mathf.Sin(i * 2.1f), spread * 0.24f, 1f).normalized;
                fan.AddHair(new Vector3(0f, spread * 0.003f, -0.008f), direction, Vector3.zero, 0.072f - 0.014f * spread * spread, 0.00085f, Color.clear);
            }

            return fan.Build("Chaetae");
        }

        private static Vector2[] Cells(params int[] pairs)
        {
            var cells = new Vector2[pairs.Length / 2];
            for (var i = 0; i < cells.Length; i++) cells[i] = new Vector2(pairs[i * 2], pairs[i * 2 + 1] * 0.001f);
            return cells;
        }

        // Vertex colour blue: how much of what is inside shows through.
        private static Mesh Interior(Mesh mesh, float amount)
        {
            var colours = new Color[mesh.vertexCount];
            for (var i = 0; i < colours.Length; i++) colours[i] = new Color(0f, 0f, amount, 1f);
            mesh.colors = colours;
            return mesh;
        }

        // Recalculated normals differ on the two sides of the line where a ring closes; they are made equal.
        private static void SealSeam(Mesh mesh, int sides)
        {
            var normals = mesh.normals;
            var rings = mesh.vertexCount / (sides + 1);
            for (var r = 0; r < rings; r++)
            {
                var a = r * (sides + 1);
                var b = a + sides;
                if (b >= normals.Length) break;
                normals[a] = normals[b] = (normals[a] + normals[b]).normalized;
            }

            mesh.normals = normals;
        }
    }
}
