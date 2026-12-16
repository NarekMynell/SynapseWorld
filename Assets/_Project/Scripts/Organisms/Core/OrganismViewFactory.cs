using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Configs;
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

        public IOrganismView CreateWorm(IWormPose pose) => Worm("C. elegans", pose, _materials.Worm);

        // The male, with the fan of his tail: a clear web stretched over nine pairs of rays, and the two spicules.
        public IOrganismView CreateMaleWorm(IMaleWormPose pose)
        {
            var view = Worm("C. elegans male", pose, _materials.WormMale);
            var fan = Part(view.transform, "Fan", Shared("worm-fan", BuildFan), _materials.Tunic, Vector3.zero, Quaternion.identity, false);
            var rays = Part(fan, "Rays", Shared("worm-rays", BuildRays), _materials.Notochord, Vector3.zero, Quaternion.identity, false);
            var spicules = Part(fan, "Spicules", Shared("worm-spicules", BuildSpicules), _materials.Chaeta, Vector3.zero, Quaternion.identity, false);
            rays.gameObject.name = "Rays";
            view.Dress(fan, spicules, pose);
            return view;
        }

        private WormView Worm(string name, IWormPose pose, Material material)
        {
            var go = Root(name);
            var view = go.AddComponent<WormView>();
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.isTrigger = true;
            view.Bind(pose, material, filter, renderer, hitbox);
            return view;
        }

        // In the frame of the tail: -Z backward, Y toward the belly. Widest behind the middle, closing at the tip.
        private static Vector3 FanEdge(float t, float side) =>
            new Vector3(side * 0.034f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(0.12f + 0.80f * t, 0f, 1f)), 0.7f), 0.004f + 0.006f * Mathf.Sin(Mathf.PI * t), 0.012f - 0.062f * t);

        private static Mesh BuildFan()
        {
            const int steps = 18;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var axis = new Vector3(0f, 0f, 0.012f - 0.052f * t);
                vertices.Add(FanEdge(t, -1f));
                vertices.Add(axis);
                vertices.Add(FanEdge(t, 1f));
                if (i == steps) break;
                var k = i * 3;
                foreach (var a in new[] { k, k + 1 }) triangles.AddRange(new[] { a, a + 1, a + 3, a + 1, a + 4, a + 3, a, a + 3, a + 1, a + 1, a + 3, a + 4 });
            }

            var mesh = new Mesh { name = "Fan" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(vertices.ConvertAll(_ => Vector3.up));
            mesh.SetColors(vertices.ConvertAll(_ => new Color(0f, 0f, 0f, 1f)));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRays()
        {
            var rays = new MeshAssembly();
            for (var i = 0; i < 9; i++)
            {
                var t = 0.08f + i * 0.105f;
                foreach (var side in new[] { -1f, 1f })
                {
                    var root = new Vector3(side * 0.004f, 0f, 0.016f - 0.044f * t);
                    var edge = FanEdge(t, side) - root;
                    rays.AddHair(root, edge.normalized, Vector3.zero, edge.magnitude, 0.0016f, Color.clear);
                }
            }

            return rays.Build("Rays");
        }

        private static Mesh BuildSpicules()
        {
            var pair = new MeshAssembly();
            foreach (var side in new[] { -1f, 1f }) pair.AddHair(new Vector3(side * 0.003f, 0f, 0f), new Vector3(0f, 0.75f, -0.65f).normalized, Vector3.zero, 0.034f, 0.0018f, Color.clear);
            return pair.Build("Spicules");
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
    }
}
