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

        public IOrganismView CreateFly(IFlyPose pose)
        {
            var go = Root("D. melanogaster");
            Part(go.transform, "Thorax", Shared("thorax", () => MeshKit.Ellipsoid(new Vector3(0.44f, 0.42f, 0.56f))), _materials.FlyThorax, Vector3.zero, Quaternion.identity);
            Part(go.transform, "Abdomen", Shared("abdomen", () => MeshKit.Ellipsoid(new Vector3(0.46f, 0.40f, 0.78f))), _materials.FlyAbdomen, new Vector3(0f, -0.06f, -1.0f), Quaternion.Euler(-8f, 0f, 0f));
            var head = Part(go.transform, "Head", Shared("head", () => MeshKit.Ellipsoid(new Vector3(0.40f, 0.34f, 0.30f))), _materials.FlyThorax, new Vector3(0f, 0.12f, 0.72f), Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(head, "Eye", Shared("eye", () => MeshKit.Ellipsoid(new Vector3(0.26f, 0.32f, 0.26f), 32, 24)), _materials.FlyEye, new Vector3(0.22f * side, 0.02f, 0.02f), Quaternion.Euler(0f, 18f * side, 0f));
                var antenna = Shared("antenna", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.08f, 0.12f), new Vector3(0f, 0.05f, 0.22f) }, new[] { 0.045f, 0.05f, 0.02f }, 6));
                Part(head, "Antenna", antenna, _materials.FlyLeg, new Vector3(0.06f * side, 0.12f, 0.27f), Quaternion.Euler(0f, 12f * side, 0f));
                var arista = Shared("arista", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.05f, 0.2f), new Vector3(0f, 0.12f, 0.36f) }, new[] { 0.012f, 0.008f, 0.004f }, 4));
                Part(head, "Arista", arista, _materials.FlyLeg, new Vector3(0.08f * side, 0.2f, 0.46f), Quaternion.Euler(-20f, 35f * side, 0f));
            }

            var proboscis = Part(head, "Proboscis", Shared("proboscis", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, -0.12f, 0.25f), new Vector3(0f, -0.2f, 0.45f) }, new[] { 0.07f, 0.06f, 0.09f }, 8)),
                _materials.FlyThorax, new Vector3(0f, -0.22f, 0.12f), Quaternion.Euler(25f, 0f, 0f));
            var wing = Shared("wing", () => MeshKit.Leaf(2.2f, 0.95f, 12, 0.02f, 0f, 0.9f));
            var leftWing = Part(go.transform, "Wing L", wing, _materials.Wing, new Vector3(-0.18f, 0.3f, 0.25f), Quaternion.identity, false);
            var rightWing = Part(go.transform, "Wing R", wing, _materials.Wing, new Vector3(0.18f, 0.3f, 0.25f), Quaternion.identity, false);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(go.transform, "Haltere", Shared("haltere", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0.05f, -0.15f) }, new[] { 0.015f, 0.05f }, 6)), _materials.FlyAbdomen,
                    new Vector3(0.28f * side, 0.18f, -0.4f), Quaternion.Euler(0f, 20f * side, 0f));
            }

            var segment = Shared("segment", () => MeshKit.Tube(new[] { Vector3.zero, Vector3.forward }, new[] { 1f, 0.8f }, 6));
            var femurs = new Transform[6];
            var tibiae = new Transform[6];
            for (var leg = 0; leg < 6; leg++)
            {
                femurs[leg] = Part(go.transform, "Femur", segment, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
                tibiae[leg] = Part(go.transform, "Tibia", segment, _materials.FlyLeg, Vector3.zero, Quaternion.identity);
            }

            var hitbox = go.AddComponent<CapsuleCollider>();
            hitbox.radius = 0.6f;
            hitbox.height = 2.6f;
            hitbox.direction = 2;
            hitbox.center = new Vector3(0f, 0f, -0.1f);
            hitbox.isTrigger = true;
            var view = go.AddComponent<FlyView>();
            view.Bind(pose, femurs, tibiae, leftWing, rightWing, proboscis, hitbox);
            return view;
        }

        public IOrganismView CreateCiona(ICionaPose pose)
        {
            var go = Root("C. intestinalis");
            Part(go.transform, "Trunk", Shared("ciona-trunk", () => Banded(MeshKit.Ellipsoid(new Vector3(0.17f, 0.16f, 0.24f)), 0f, 0f, 0.3f)), _materials.Larva, new Vector3(0f, 0f, 0.15f), Quaternion.identity, false);
            Part(go.transform, "Ocellus", Shared("ocellus", () => MeshKit.Ellipsoid(new Vector3(0.022f, 0.026f, 0.02f), 12, 8)), _materials.Pigment, new Vector3(0.03f, 0.05f, 0.2f), Quaternion.identity);
            Part(go.transform, "Otolith", Shared("otolith", () => MeshKit.Ellipsoid(Vector3.one * 0.014f, 10, 8)), _materials.Pigment, new Vector3(-0.01f, 0.035f, 0.25f), Quaternion.identity);
            foreach (var x in new[] { -0.05f, 0.05f, 0f })
            {
                Part(go.transform, "Papilla", Shared("papilla", () => MeshKit.Ellipsoid(new Vector3(0.025f, 0.025f, 0.035f), 10, 8)), _materials.Larva, new Vector3(x, x == 0f ? -0.05f : 0.03f, 0.38f), Quaternion.identity, false);
            }

            var tail = BuildTail();
            var tailObject = Part(go.transform, "Tail", tail, _materials.Larva, Vector3.zero, Quaternion.identity, false);
            Part(tailObject, "Notochord", Shared("notochord", () => MeshKit.Tube(new[] { new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0f, -0.75f) }, new[] { 0.03f, 0.012f }, 8)), _materials.Larva, Vector3.zero, Quaternion.identity, false);
            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.radius = 0.5f;
            hitbox.isTrigger = true;
            var view = go.AddComponent<CionaView>();
            view.Bind(pose, tail, hitbox);
            return view;
        }

        public IOrganismView CreatePlatynereis(IPlatynereisPose pose)
        {
            var go = Root("P. dumerilii");
            var body = Part(go.transform, "Body", Shared("platy-body", () => Banded(MeshKit.Ellipsoid(new Vector3(0.075f, 0.07f, 0.095f), 32, 20), 0.015f, 0.012f, 0f)), _materials.Larva, Vector3.zero, Quaternion.identity, false);
            foreach (var p in new[] { new Vector3(-0.025f, 0.045f, 0.05f), new Vector3(0.025f, 0.045f, 0.05f), new Vector3(-0.03f, 0.04f, 0.035f), new Vector3(0.03f, 0.04f, 0.035f) })
            {
                Part(go.transform, "Eye", Shared("platy-eye", () => MeshKit.Ellipsoid(Vector3.one * 0.008f, 10, 8)), _materials.FlyEye, p, Quaternion.identity);
            }

            foreach (var p in new[] { new Vector3(-0.025f, -0.01f, -0.02f), new Vector3(0.025f, -0.01f, -0.02f), new Vector3(-0.022f, -0.012f, -0.05f), new Vector3(0.022f, -0.012f, -0.05f) })
            {
                Part(go.transform, "Lipid droplet", Shared("lipid", () => MeshKit.Ellipsoid(Vector3.one * 0.016f, 12, 10)), _materials.Lipid, p, Quaternion.identity);
            }

            var bristle = Shared("chaeta", () => MeshKit.Tube(new[] { Vector3.zero, new Vector3(0f, 0f, 0.09f) }, new[] { 0.002f, 0.0005f }, 4, false));
            var chaetae = new List<Transform>();
            for (var segmentIndex = 0; segmentIndex < 3; segmentIndex++)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    for (var k = 0; k < 5; k++)
                    {
                        var origin = new Vector3(0.07f * side, -0.01f, -0.03f - segmentIndex * 0.022f);
                        chaetae.Add(Part(go.transform, "Chaeta", bristle, _materials.Pigment, origin, Quaternion.Euler(-10f + k * 5f, 100f * side + k * 4f * side, 0f)));
                    }
                }
            }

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

        private static Mesh BuildTail()
        {
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (var i = 0; i <= 24; i++)
            {
                var t = i / 24f;
                path.Add(new Vector3(0f, 0f, -0.02f - t * 0.8f));
                radii.Add(Mathf.Lerp(0.07f, 0.008f, t * t));
            }

            var tube = MeshKit.Tube(path, radii, 10);
            var vertices = tube.vertices;
            for (var i = 0; i < vertices.Length; i++) vertices[i].y *= 2.4f;
            tube.vertices = vertices;
            tube.RecalculateNormals();
            return tube;
        }
    }
}
