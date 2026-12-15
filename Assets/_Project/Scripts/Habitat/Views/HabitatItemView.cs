using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Habitat.Items;
using UnityEngine;

namespace SynapseWorld.Habitat.Views
{
    [DisallowMultipleComponent]
    internal sealed class HabitatItemView : MonoBehaviour, IHabitatItemView
    {
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private const int CarriedLayer = 2;

        private Vector3 _fullScale = Vector3.one;
        private Quaternion _spin = Quaternion.identity;
        private int _layer;
        private RigidProp _rigid;
        private float _holdHeight;

        public IHabitatItem Item { get; private set; }

        public Collider[] Colliders { get; private set; } = System.Array.Empty<Collider>();

        public void Bind(IHabitatItem item)
        {
            Item = item;
            _fullScale = transform.localScale;
            _layer = gameObject.layer;
            _spin = Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, item.Normal)) * transform.rotation;
            Colliders = GetComponentsInChildren<Collider>();
        }

        public Vector3 Position => transform.position;

        public void MakeRigid(IPropRegistry registry)
        {
            _rigid = new RigidProp(gameObject, registry);
            _holdHeight = 0.6f + Item.Substance.Radius * 0.3f;
        }

        public void Place(Vector3 position, Vector3 normal)
        {
            var rotation = Quaternion.FromToRotation(Vector3.up, normal) * _spin;
            if (_rigid != null) _rigid.Place(position + normal * _holdHeight, rotation);
            else transform.SetPositionAndRotation(position, rotation);
        }

        public void SetCarried(bool carried)
        {
            var layer = carried ? CarriedLayer : _layer;
            foreach (var part in GetComponentsInChildren<Transform>()) part.gameObject.layer = layer;
            if (_rigid == null) return;
            if (carried) _rigid.Hold();
            else _rigid.Release();
        }

        public void Own(Mesh mesh) => _meshes.Add(mesh);

        public void ShowAmount(float amount) => transform.localScale = _fullScale * Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(Mathf.Clamp01(amount)));

        public void Dispose()
        {
            foreach (var mesh in _meshes) mesh.SafeDestroy();
            _meshes.Clear();
            if (this == null) return;
            gameObject.SafeDestroy();
        }
    }
}
