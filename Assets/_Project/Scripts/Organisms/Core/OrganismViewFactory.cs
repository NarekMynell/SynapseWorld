using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Platynereis;
using SynapseWorld.Organisms.Views;
using SynapseWorld.Organisms.Worm;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Core
{
    // Builds the visible bodies. Shared meshes are made once and destroyed with the factory; per-animal meshes belong
    // to their view.
    internal sealed partial class OrganismViewFactory : IOrganismViewFactory, IDisposable
    {
        private readonly OrganismsConfig _config;
        private readonly IOrganismMaterials _materials;
        private readonly Transform _root;
        private readonly int _layer;
        private readonly Dictionary<string, Mesh> _shared = new Dictionary<string, Mesh>();

        public OrganismViewFactory(OrganismsConfig config, IOrganismMaterials materials, Transform root)
        {
            _config = config;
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
