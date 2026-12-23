using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // Draws a fly: its skin posed part by part (FlyPosture, SWParts.hlsl) and its two wings.
    [DisallowMultipleComponent]
    public sealed class FlyView : MonoBehaviour, IOrganismView
    {
        // Wings beat too fast to be seen; what is shown is slow enough to read as a beat.
        private const float WingbeatShown = 34f;
        private const float SongShown = 27f;
        private static readonly int PartsId = Shader.PropertyToID("_Parts");

        private IFlyPose _pose;
        private IFlyPosture _posture;
        private Transform _leftWing;
        private Transform _rightWing;
        private MeshFilter[] _outline;
        private Renderer[] _skins;
        private Collider _collider;
        private MaterialPropertyBlock _look;

        public Collider Collider => _collider;

        // The outline is what a drawing round the animal is made from: skin first, then wings.
        internal void Bind(IFlyPose pose, IFlyPosture posture, Renderer[] skins, MeshFilter[] outline, Transform leftWing, Transform rightWing, Collider hitbox)
        {
            _pose = pose;
            _posture = posture;
            _skins = skins;
            _outline = outline;
            _leftWing = leftWing;
            _rightWing = rightWing;
            _collider = hitbox;
            _look = new MaterialPropertyBlock();
            transform.localScale = Vector3.one * pose.Anatomy.Size;
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            _posture.Take(_pose);
            _look.SetVectorArray(PartsId, _posture.Rows);
            foreach (var skin in _skins) skin.SetPropertyBlock(_look);
            HoldWing(_leftWing, -1f, _pose.Bearing.LeftWing);
            HoldWing(_rightWing, 1f, _pose.Bearing.RightWing);
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            for (var i = 0; i < _outline.Length; i++)
            {
                shapes.Add(new DrawnShape(_outline[i].sharedMesh, _outline[i].transform.localToWorldMatrix, default, i == 0 ? _posture.Rows : null));
            }
        }

        public void Dispose()
        {
            if (this == null) return;
            gameObject.SafeDestroy();
        }

        private void HoldWing(Transform wing, float side, float extended)
        {
            if (_pose.Flying)
            {
                var stroke = Mathf.Sin(_pose.Time * 2f * Mathf.PI * WingbeatShown) * 68f;
                wing.localRotation = Quaternion.Euler(0f, side * (92f - stroke * 0.25f), side * stroke);
                return;
            }

            // At rest the wings lie flat over the abdomen, the right one on the left.
            var folded = Quaternion.LookRotation(new Vector3(-0.13f * side, side > 0f ? 0.185f : 0.15f, -1f), new Vector3(0.05f * side, 1f, 0.15f));
            if (extended < 1e-3f)
            {
                wing.localRotation = folded;
                return;
            }

            // Out for the song or pushed aside: level, the leading edge forward, and in song it beats.
            var beat = _pose.Bearing.Song * 13f * Mathf.Sin(_pose.Time * 2f * Mathf.PI * SongShown);
            var spread = Quaternion.AngleAxis(beat, Vector3.forward) * Quaternion.LookRotation(new Vector3(side, 0.10f, -0.12f), new Vector3(0f, 1f, 0.12f));
            wing.localRotation = Quaternion.Slerp(folded, spread, extended);
        }
    }
}
