using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Platynereis;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    [DisallowMultipleComponent]
    public sealed class PlatynereisView : MonoBehaviour, IOrganismView
    {
        private static readonly int CiliaId = Shader.PropertyToID("_CiliaActivity");

        private IPlatynereisPose _pose;
        private MeshRenderer _cilia;
        private Transform[] _chaetae;
        private Quaternion[] _restRotation;
        private Collider _collider;
        private MaterialPropertyBlock _block;

        private MeshFilter[] _parts;

        public Collider Collider => _collider;

        public void Bind(IPlatynereisPose pose, MeshRenderer cilia, Transform[] chaetae, Collider hitbox)
        {
            _pose = pose;
            _cilia = cilia;
            _chaetae = chaetae;
            _collider = hitbox;
            _parts = GetComponentsInChildren<MeshFilter>();
            _restRotation = new Quaternion[chaetae.Length];
            for (var i = 0; i < chaetae.Length; i++) _restRotation[i] = chaetae[i].localRotation;
            _block = new MaterialPropertyBlock();
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            _block.SetFloat(CiliaId, _pose.Ciliation);
            _cilia.SetPropertyBlock(_block);
            for (var i = 0; i < _chaetae.Length; i++)
            {
                var side = _chaetae[i].localPosition.x < 0f ? -1f : 1f;
                // Startled, the larva throws its bristles out to the sides and forward.
                _chaetae[i].localRotation = Quaternion.Euler(0f, -side * 48f * _pose.Chaetae, 0f) * _restRotation[i];
            }
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            foreach (var part in _parts) shapes.Add(new DrawnShape(part.sharedMesh, part.transform.localToWorldMatrix));
        }

        public void Dispose()
        {
            if (this == null) return;
            gameObject.SafeDestroy();
        }
    }
}
