using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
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
