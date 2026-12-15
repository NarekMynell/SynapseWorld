using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Habitat.Items;
using UnityEngine;

namespace SynapseWorld.Habitat.Views
{
    [DisallowMultipleComponent]
    public sealed class HabitatItemView : MonoBehaviour, IHabitatItemView
    {
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private Vector3 _fullScale = Vector3.one;

        public IHabitatItem Item { get; private set; }

        public void Bind(IHabitatItem item)
        {
            Item = item;
            _fullScale = transform.localScale;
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
