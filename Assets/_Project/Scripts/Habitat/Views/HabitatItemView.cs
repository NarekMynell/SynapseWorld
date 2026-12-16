using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Items;
using UnityEngine;

namespace SynapseWorld.Habitat.Views
{
    [DisallowMultipleComponent]
    internal sealed class HabitatItemView : MonoBehaviour, IHabitatItemView
    {
        // The size is changed in visible steps only: every change makes the physics engine rebuild the solid shape.
        private const float ScaleStep = 0.015f;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<MeshFilter> _parts = new List<MeshFilter>();
        private float _scale = 1f;

        public Transform Root => transform;

        public Vector3 Position => transform.position;

        public Collider[] Colliders { get; private set; } = System.Array.Empty<Collider>();

        public void Bind() => Colliders = GetComponents<Collider>();

        public void AddPart(Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name) { layer = gameObject.layer };
            part.transform.SetParent(transform, false);
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            _parts.Add(filter);
            Own(mesh);
        }

        public void Own(Mesh mesh) => _meshes.Add(mesh);

        public void Lay(Vector3 position, Vector3 normal)
        {
            var forward = Vector3.ProjectOnPlane(transform.forward, normal);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(Vector3.right, normal);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward.normalized, normal));
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            foreach (var part in _parts) shapes.Add(new DrawnShape(part.sharedMesh, part.transform.localToWorldMatrix));
        }

        public void ShowAmount(float amount)
        {
            var scale = Mathf.Lerp(0.3f, 1f, Mathf.Sqrt(Mathf.Clamp01(amount)));
            if (Mathf.Abs(scale - _scale) < ScaleStep) return;
            _scale = scale;
            transform.localScale = Vector3.one * scale;
        }

        public void Dispose()
        {
            foreach (var mesh in _meshes) mesh.SafeDestroy();
            _meshes.Clear();
            if (this == null) return;
            gameObject.SafeDestroy();
        }
    }
}
