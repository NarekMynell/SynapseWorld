using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // The trunk is stiff; the tail, with everything in it, bends from side to side in a wave that grows toward its tip.
    // The bending is the shader's work (SWTail.hlsl), so every larva is drawn from the same meshes.
    [DisallowMultipleComponent]
    public sealed class CionaView : MonoBehaviour, IOrganismView
    {
        private const float TailLength = 0.85f;
        private static readonly int TailId = Shader.PropertyToID("_Tail");

        private ICionaPose _pose;
        private Renderer[] _tail;
        private MeshFilter[] _parts;
        private Collider _collider;
        private MaterialPropertyBlock _look;
        private Vector4 _bend;

        public Collider Collider => _collider;

        public void Bind(ICionaPose pose, Renderer[] tail, Collider hitbox)
        {
            _pose = pose;
            _tail = tail;
            _collider = hitbox;
            _parts = GetComponentsInChildren<MeshFilter>();
            _look = new MaterialPropertyBlock();
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            var bend = new Vector4(_pose.Beat, _pose.BeatPhase, _pose.Lean, TailLength);
            if (bend.Equals(_bend)) return;
            _bend = bend;
            _look.SetVector(TailId, bend);
            foreach (var part in _tail) part.SetPropertyBlock(_look);
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            foreach (var part in _parts) shapes.Add(new DrawnShape(part.sharedMesh, part.transform.localToWorldMatrix, IsTail(part) ? _bend : default));
        }

        public void Dispose()
        {
            if (this == null) return;
            gameObject.SafeDestroy();
        }

        private bool IsTail(MeshFilter part)
        {
            foreach (var renderer in _tail) if (renderer.gameObject == part.gameObject) return true;
            return false;
        }
    }
}
