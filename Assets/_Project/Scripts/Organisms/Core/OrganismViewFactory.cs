using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Platynereis;
using SynapseWorld.Organisms.Views;
using SynapseWorld.Organisms.Worm;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Core
{
    // Builds the visible bodies. Shared meshes are made once and destroyed with the factory; per-animal meshes belong
    // to their view.
    internal sealed class OrganismViewFactory : IOrganismViewFactory, IDisposable
    {
        private readonly IOrganismMaterials _materials;
        private readonly Transform _root;
        private readonly int _layer;
        private readonly Dictionary<string, Mesh> _shared = new Dictionary<string, Mesh>();

        public OrganismViewFactory(IOrganismMaterials materials, Transform root)
        {
            _materials = materials;
            _root = root;
            _layer = LayerMask.NameToLayer(HabitatLayers.Organisms);
        }

        public IOrganismView CreateWorm(IWormPose pose)
        {
            var go = Root("C. elegans");
            var view = go.AddComponent<WormView>();
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.isTrigger = true;
            view.Bind(pose, _materials.Worm, filter, renderer, hitbox);
            return view;
        }

        // Drosophila melanogaster, female, about 2.6 mm: thorax centre at the origin, head forward (+Z).
        public IOrganismView CreateFly(IFlyPose pose)
        {
            var go = Root("D. melanogaster");
            var body = go.transform;
            Part(body, "Thorax", Shared("fly-thorax", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.56f, 0.10f, 0.12f, 0.08f, 0.10f), new LoftSection(-0.46f, 0.26f, 0.30f, 0.22f, 0.07f),
                new LoftSection(-0.28f, 0.41f, 0.43f, 0.36f, 0.03f), new LoftSection(-0.02f, 0.47f, 0.48f, 0.42f, 0.02f),
                new LoftSection(0.22f, 0.44f, 0.45f, 0.40f, 0.02f), new LoftSection(0.42f, 0.33f, 0.33f, 0.30f, 0.03f),
                new LoftSection(0.55f, 0.17f, 0.17f, 0.15f, 0.05f), new LoftSection(0.62f, 0.09f, 0.09f, 0.08f, 0.07f),
            }, 24)), _materials.FlyThorax, Vector3.zero, Quaternion.identity);
            Part(body, "Scutellum", Shared("fly-scutellum", () => MeshKit.Ellipsoid(new Vector3(0.24f, 0.11f, 0.17f), 20, 12)), _materials.FlyThorax,
                new Vector3(0f, 0.3f, -0.5f), Quaternion.Euler(12f, 0f, 0f));
            Part(body, "Abdomen", Shared("fly-abdomen", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.88f, 0.05f, 0.05f, 0.05f, -0.16f), new LoftSection(-1.78f, 0.16f, 0.15f, 0.14f, -0.15f),
                new LoftSection(-1.58f, 0.33f, 0.30f, 0.27f, -0.12f), new LoftSection(-1.32f, 0.45f, 0.40f, 0.37f, -0.09f),
                new LoftSection(-1.04f, 0.50f, 0.44f, 0.41f, -0.06f), new LoftSection(-0.78f, 0.46f, 0.41f, 0.37f, -0.04f),
                new LoftSection(-0.58f, 0.33f, 0.30f, 0.26f, -0.02f), new LoftSection(-0.46f, 0.18f, 0.17f, 0.15f, 0f),
            }, 24)), _materials.FlyAbdomen, Vector3.zero, Quaternion.identity);

            var head = Part(body, "Head", Shared("fly-head", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.2f, 0.16f, 0.14f, 0.13f), new LoftSection(-0.13f, 0.36f, 0.30f, 0.27f), new LoftSection(-0.02f, 0.42f, 0.34f, 0.31f),
                new LoftSection(0.1f, 0.36f, 0.31f, 0.28f), new LoftSection(0.2f, 0.22f, 0.21f, 0.2f), new LoftSection(0.26f, 0.09f, 0.1f, 0.1f),
            }, 22)), _materials.FlyThorax, new Vector3(0f, 0.14f, 0.84f), Quaternion.identity);
            var eye = Shared("fly-eye", () => MeshKit.Ellipsoid(new Vector3(0.2f, 0.3f, 0.25f), 32, 24));
            var antennaBase = Shared("fly-pedicel", () => MeshKit.Ellipsoid(new Vector3(0.045f, 0.045f, 0.05f), 12, 8));
            var funiculus = Shared("fly-funiculus", () => MeshKit.Ellipsoid(new Vector3(0.042f, 0.075f, 0.042f), 12, 10));
            var arista = Shared("fly-arista", BuildArista);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(head, "Eye", eye, _materials.FlyEye, new Vector3(0.27f * side, 0.03f, 0f), Quaternion.Euler(0f, 24f * side, -8f * side));
                Part(head, "Pedicel", antennaBase, _materials.FlyLeg, new Vector3(0.075f * side, 0.06f, 0.26f), Quaternion.identity);
                Part(head, "Funiculus", funiculus, _materials.FlyLeg, new Vector3(0.08f * side, -0.02f, 0.3f), Quaternion.Euler(-20f, 0f, 0f));
                Part(head, "Arista", arista, _materials.Pigment, new Vector3(0.09f * side, 0.02f, 0.31f), Quaternion.Euler(-28f, 42f * side, 0f));
            }

            var ocellus = Shared("fly-ocellus", () => MeshKit.Ellipsoid(Vector3.one * 0.026f, 10, 8));
            foreach (var p in new[] { new Vector3(0f, 0.335f, 0.03f), new Vector3(-0.05f, 0.33f, -0.03f), new Vector3(0.05f, 0.33f, -0.03f) })
            {
                Part(head, "Ocellus", ocellus, _materials.FlyEye, p, Quaternion.identity);
            }

            var rostrum = Part(head, "Rostrum", Shared("fly-rostrum", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.3f) }, new[] { 0.1f, 0.075f }, 10)),
                _materials.FlyThorax, new Vector3(0f, -0.24f, 0.1f), Quaternion.identity);
            var haustellum = Part(rostrum, "Haustellum", Shared("fly-haustellum", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.27f) }, new[] { 0.07f, 0.055f }, 10)),
                _materials.FlyLeg, new Vector3(0f, 0f, 0.3f), Quaternion.identity);
            Part(haustellum, "Labellum", Shared("fly-labellum", () => MeshKit.Ellipsoid(new Vector3(0.11f, 0.075f, 0.06f), 14, 10)), _materials.FlyLeg,
                new Vector3(0f, 0f, 0.29f), Quaternion.identity);

            Part(body, "Bristles", Shared("fly-bristles", BuildBristles), _materials.Pigment, Vector3.zero, Quaternion.identity, false);

            var wing = Shared("fly-wing", () => MeshKit.Leaf(2.35f, 1.02f, 14, 0.015f, 0f, 0.62f));
            var leftWing = Part(body, "Wing L", wing, _materials.Wing, new Vector3(-0.2f, 0.36f, 0.12f), Quaternion.identity, false);
            var rightWing = Part(body, "Wing R", wing, _materials.Wing, new Vector3(0.2f, 0.37f, 0.12f), Quaternion.identity, false);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(body, "Haltere", Shared("fly-haltere", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.03f, -0.13f), new Vector3(0f, 0.05f, -0.17f) }, new[] { 0.014f, 0.016f, 0.05f }, 8)),
                    _materials.FlyLeg, new Vector3(0.3f * side, 0.14f, -0.36f), Quaternion.Euler(0f, -35f * side, 0f));
            }

            var segment = Shared("fly-leg-segment", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.5f), Vector3.forward }, new[] { 0.9f, 1f, 0.72f }, 8));
            var tarsus = Shared("fly-tarsus", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.8f), Vector3.forward }, new[] { 1f, 0.8f, 0.35f }, 6));
            var coxae = new Transform[6];
            var femurs = new Transform[6];
            var tibiae = new Transform[6];
            var tarsi = new Transform[6];
            for (var leg = 0; leg < 6; leg++)
            {
                coxae[leg] = Part(body, "Coxa", segment, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
                femurs[leg] = Part(body, "Femur", segment, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
                tibiae[leg] = Part(body, "Tibia", segment, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
                tarsi[leg] = Part(body, "Tarsus", tarsus, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
            }

            var hitbox = go.AddComponent<CapsuleCollider>();
            hitbox.radius = 0.6f;
            hitbox.height = 2.8f;
            hitbox.direction = 2;
            hitbox.center = new Vector3(0f, 0f, -0.35f);
            hitbox.isTrigger = true;
            var view = go.AddComponent<FlyView>();
            view.Bind(pose, coxae, femurs, tibiae, tarsi, leftWing, rightWing, rostrum, haustellum, hitbox);
            return view;
        }

        // The feathery sense hair of the antenna: a shaft with side branches.
        private static Mesh BuildArista()
        {
            var meshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            meshes.Add(MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.04f, 0.16f), new Vector3(0f, 0.1f, 0.3f) }, new[] { 0.011f, 0.007f, 0.003f }, 5));
            transforms.Add(Matrix4x4.identity);
            var branch = MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.09f, 0.03f) }, new[] { 0.005f, 0.002f }, 4);
            for (var i = 0; i < 6; i++)
            {
                var t = 0.25f + i * 0.12f;
                var at = new Vector3(0f, 0.04f * t / 0.5f, 0.3f * t);
                meshes.Add(branch);
                transforms.Add(Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, i % 2 == 0 ? 35f : -145f), Vector3.one * (1f - t * 0.4f)));
            }

            var arista = MeshKit.Combine(meshes, transforms, "Arista");
            foreach (var m in meshes) m.SafeDestroy();
            return arista;
        }

        // The large bristles of the back of the thorax, the scutellum and the top of the head.
        private static Mesh BuildBristles()
        {
            var bristle = MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.16f, -0.06f), new Vector3(0f, 0.27f, -0.17f) }, new[] { 0.012f, 0.008f, 0.002f }, 5);
            var meshes = new List<Mesh>();
            var transforms = new List<Matrix4x4>();
            var roots = new[]
            {
                new Vector3(0.14f, 0.45f, 0.18f), new Vector3(0.24f, 0.4f, 0.02f), new Vector3(0.13f, 0.47f, -0.1f), new Vector3(0.22f, 0.38f, -0.26f),
                new Vector3(0.3f, 0.3f, 0.2f), new Vector3(0.1f, 0.38f, -0.56f), new Vector3(0.2f, 0.33f, -0.5f),
                new Vector3(0.1f, 0.46f, 0.92f), new Vector3(0.16f, 0.42f, 0.8f),
            };
            foreach (var root in roots)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var p = new Vector3(root.x * side, root.y, root.z);
                    meshes.Add(bristle);
                    transforms.Add(Matrix4x4.TRS(p, Quaternion.Euler(-10f, 0f, -22f * side * Mathf.Sign(root.x)), Vector3.one * (root.z > 0.6f ? 0.6f : 1f)));
                }
            }

            var all = MeshKit.Combine(meshes, transforms, "Bristles");
            bristle.SafeDestroy();
            return all;
        }

        // Ciona intestinalis tadpole larva, about 1.1 mm: an ovoid trunk with three adhesive papillae in front and
        // the two pigment spots of the sensory vesicle, and a muscular tail with the notochord inside and a fin of
        // tunic above and below.
        public IOrganismView CreateCiona(ICionaPose pose)
        {
            var go = Root("C. intestinalis");
            Part(go.transform, "Trunk", Shared("ciona-trunk", () => Banded(MeshKit.Loft(new[]
            {
                new LoftSection(-0.03f, 0.06f, 0.075f, 0.075f), new LoftSection(0.03f, 0.115f, 0.125f, 0.115f), new LoftSection(0.12f, 0.16f, 0.16f, 0.145f),
                new LoftSection(0.22f, 0.17f, 0.155f, 0.15f), new LoftSection(0.3f, 0.14f, 0.13f, 0.125f), new LoftSection(0.355f, 0.085f, 0.085f, 0.08f),
                new LoftSection(0.385f, 0.035f, 0.04f, 0.04f),
            }, 24), 0f, 0f, 0.3f)), _materials.Larva, Vector3.zero, Quaternion.identity, false);
            Part(go.transform, "Ocellus", Shared("ocellus", () => MeshKit.Ellipsoid(new Vector3(0.022f, 0.026f, 0.02f), 12, 8)), _materials.Pigment, new Vector3(0.04f, 0.135f, 0.2f), Quaternion.identity);
            Part(go.transform, "Otolith", Shared("otolith", () => MeshKit.Ellipsoid(Vector3.one * 0.014f, 10, 8)), _materials.Pigment, new Vector3(-0.015f, 0.142f, 0.245f), Quaternion.identity);
            var papilla = Shared("papilla", () => MeshKit.Loft(new[]
            {
                new LoftSection(0f, 0.022f, 0.022f, 0.022f), new LoftSection(0.03f, 0.018f, 0.018f, 0.018f), new LoftSection(0.05f, 0.024f, 0.024f, 0.024f),
                new LoftSection(0.062f, 0.008f, 0.008f, 0.008f),
            }, 10));
            foreach (var p in new[] { new Vector3(-0.055f, 0.045f, 0.36f), new Vector3(0.055f, 0.045f, 0.36f), new Vector3(0f, -0.055f, 0.365f) })
            {
                Part(go.transform, "Papilla", papilla, _materials.Larva, p, Quaternion.LookRotation(new Vector3(p.x * 2.2f, p.y * 2.2f, 1f)), false);
            }

            var tail = BuildTail();
            var tailObject = Part(go.transform, "Tail", tail, _materials.Larva, Vector3.zero, Quaternion.identity, false);
            Part(tailObject, "Notochord", Shared("notochord", () => MeshKit.Tube(new[] { new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0f, -0.78f) }, new[] { 0.026f, 0.008f }, 8)), _materials.Larva, Vector3.zero, Quaternion.identity, false);
            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.radius = 0.5f;
            hitbox.isTrigger = true;
            var view = go.AddComponent<CionaView>();
            view.Bind(pose, tail, hitbox);
            return view;
        }

        // Platynereis dumerilii nectochaete larva, about 0.25 mm: a broad head with two pairs of eyes, the prototroch
        // (a ring of cilia) behind it, three segments each with a pair of parapodia carrying bristles, and a small tail
        // end with two cirri.
        public IOrganismView CreatePlatynereis(IPlatynereisPose pose)
        {
            var go = Root("P. dumerilii");
            var body = Part(go.transform, "Body", Shared("platy-body", () => Banded(MeshKit.Loft(new[]
            {
                new LoftSection(-0.132f, 0.01f, 0.01f, 0.01f), new LoftSection(-0.112f, 0.034f, 0.03f, 0.03f), new LoftSection(-0.078f, 0.054f, 0.042f, 0.04f),
                new LoftSection(-0.06f, 0.05f, 0.04f, 0.038f), new LoftSection(-0.045f, 0.061f, 0.046f, 0.044f), new LoftSection(-0.03f, 0.056f, 0.044f, 0.042f),
                new LoftSection(-0.014f, 0.066f, 0.05f, 0.046f), new LoftSection(0.004f, 0.056f, 0.046f, 0.043f), new LoftSection(0.016f, 0.06f, 0.048f, 0.045f),
                new LoftSection(0.042f, 0.07f, 0.058f, 0.05f), new LoftSection(0.075f, 0.058f, 0.05f, 0.044f), new LoftSection(0.1f, 0.032f, 0.03f, 0.028f),
                new LoftSection(0.113f, 0.008f, 0.008f, 0.008f),
            }, 28), 0.012f, 0.011f, 0f)), _materials.Larva, Vector3.zero, Quaternion.identity, false);
            foreach (var p in new[] { new Vector3(-0.024f, 0.054f, 0.052f), new Vector3(0.024f, 0.054f, 0.052f), new Vector3(-0.034f, 0.05f, 0.036f), new Vector3(0.034f, 0.05f, 0.036f) })
            {
                Part(go.transform, "Eye", Shared("platy-eye", () => MeshKit.Ellipsoid(Vector3.one * 0.008f, 10, 8)), _materials.FlyEye, p, Quaternion.identity);
            }

            foreach (var p in new[] { new Vector3(-0.022f, -0.006f, -0.018f), new Vector3(0.022f, -0.006f, -0.018f), new Vector3(-0.02f, -0.008f, -0.05f), new Vector3(0.02f, -0.008f, -0.05f) })
            {
                Part(go.transform, "Lipid droplet", Shared("lipid", () => MeshKit.Ellipsoid(Vector3.one * 0.015f, 12, 10)), _materials.Lipid, p, Quaternion.identity);
            }

            var lobe = Shared("parapodium", () => MeshKit.Ellipsoid(new Vector3(0.02f, 0.012f, 0.012f), 12, 8));
            var bristle = Shared("chaeta", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.095f) }, new[] { 0.0018f, 0.0005f }, 4));
            var chaetae = new List<Transform>();
            foreach (var z in new[] { -0.014f, -0.045f, -0.078f })
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var origin = new Vector3(0.064f * side, -0.006f, z);
                    Part(go.transform, "Parapodium", lobe, _materials.Larva, origin, Quaternion.identity, false);
                    for (var k = 0; k < 6; k++)
                    {
                        chaetae.Add(Part(go.transform, "Chaeta", bristle, _materials.Pigment, origin + new Vector3(0.012f * side, 0f, 0f),
                            Quaternion.Euler(-14f + k * 5.5f, 104f * side + (k - 2.5f) * 7f * side, 0f)));
                    }
                }
            }

            var cirrus = Shared("cirrus", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, -0.03f) }, new[] { 0.004f, 0.0015f }, 5));
            foreach (var side in new[] { -1f, 1f }) Part(go.transform, "Cirrus", cirrus, _materials.Larva, new Vector3(0.008f * side, 0f, -0.128f), Quaternion.Euler(0f, 18f * side, 0f), false);

            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.radius = 0.3f;
            hitbox.isTrigger = true;
            var view = go.AddComponent<PlatynereisView>();
            view.Bind(pose, body.GetComponent<MeshRenderer>(), chaetae.ToArray(), hitbox);
            return view;
        }

        public void Dispose()
        {
            foreach (var mesh in _shared.Values) mesh.SafeDestroy();
            _shared.Clear();
        }

        private GameObject Root(string name)
        {
            var go = new GameObject(name) { layer = _layer };
            go.transform.SetParent(_root, false);
            return go;
        }

        private Transform Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, bool shadows = true)
        {
            var go = new GameObject(name) { layer = _layer };
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go.transform;
        }

        private Mesh Shared(string key, Func<Mesh> build)
        {
            if (_shared.TryGetValue(key, out var mesh)) return mesh;
            mesh = build();
            _shared[key] = mesh;
            return mesh;
        }

        // Vertex colour: green marks a ciliary band around z = bandZ; blue tints the interior (yolk, organs).
        private static Mesh Banded(Mesh mesh, float bandZ, float bandHalfWidth, float interior)
        {
            var vertices = mesh.vertices;
            var colours = new Color[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var band = bandHalfWidth > 0f && Mathf.Abs(vertices[i].z - bandZ) < bandHalfWidth ? 1f : 0f;
                colours[i] = new Color(0f, band, interior * Mathf.Clamp01(1f - vertices[i].z * 3f), 1f);
            }

            mesh.colors = colours;
            return mesh;
        }

        // The tail: a slim muscular core, and the tunic drawn out into a fin above and below it and round the tip.
        private static Mesh BuildTail()
        {
            var sections = new List<LoftSection>();
            for (var i = 0; i <= 26; i++)
            {
                var t = 1f - i / 26f;
                var fin = 0.03f + 0.085f * Mathf.Sin(Mathf.Pow(t, 0.75f) * Mathf.PI) + 0.045f * (1f - t);
                sections.Add(new LoftSection(-0.02f - t * 0.82f, Mathf.Lerp(0.05f, 0.007f, t * t), fin, fin));
            }

            sections[0] = new LoftSection(-0.86f, 0.002f, 0.01f, 0.01f);
            return MeshKit.Loft(sections, 12);
        }
    }
}
