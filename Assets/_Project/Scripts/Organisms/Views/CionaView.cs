using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // Trunk and finned tail; the tail mesh is bent each frame by a wave that grows toward the tip.
    [DisallowMultipleComponent]
    public sealed class CionaView : MonoBehaviour, IOrganismView
    {
        private ICionaPose _pose;
        private Mesh _tail;
        private Vector3[] _rest;
        private Vector3[] _bent;
        private Collider _collider;
        private float _wave;

        private MeshFilter[] _parts;

        public Collider Collider => _collider;

        public void Bind(ICionaPose pose, Mesh tail, Collider hitbox)
        {
            _pose = pose;
            _tail = tail;
            _rest = tail.vertices;
            _bent = new Vector3[_rest.Length];
            _collider = hitbox;
            _parts = GetComponentsInChildren<MeshFilter>();
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            _wave += Time.deltaTime * 6f;
            for (var i = 0; i < _rest.Length; i++)
            {
                var v = _rest[i];
                var s = Mathf.Clamp01(-v.z / 0.8f);
                var travelling = _pose.TailAngle * Mathf.Sin(s * 4f - _wave * Mathf.Sign(_pose.TailAngle)) * 0.15f;
                var lateral = (_pose.TailAngle * s * s * 0.45f) + travelling * s;
                _bent[i] = new Vector3(v.x + lateral, v.y, v.z + Mathf.Abs(lateral) * 0.2f);
            }

            _tail.vertices = _bent;
            _tail.RecalculateNormals();
            _tail.RecalculateBounds();
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            foreach (var part in _parts) shapes.Add(new DrawnShape(part.sharedMesh, part.transform.localToWorldMatrix));
        }

        public void Dispose()
        {
            _tail.SafeDestroy();
            if (this == null) return;
            gameObject.SafeDestroy();
        }
    }
}
