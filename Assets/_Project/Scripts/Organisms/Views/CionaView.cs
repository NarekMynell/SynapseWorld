using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // The trunk is stiff; the tail, with everything in it, bends from side to side in a wave that grows toward its tip.
    [DisallowMultipleComponent]
    public sealed class CionaView : MonoBehaviour, IOrganismView
    {
        private const float TailLength = 0.85f;
        private const float WavesOnTail = 0.75f;
        private const int Joints = 24;

        private readonly Vector2[] _line = new Vector2[Joints + 1];
        private readonly Vector2[] _across = new Vector2[Joints + 1];
        private ICionaPose _pose;
        private Mesh[] _tail;
        private Vector3[][] _rest;
        private Vector3[][] _bent;
        private Vector3[][] _restNormals;
        private Vector3[][] _normals;
        private Collider _collider;
        private MeshFilter[] _parts;

        public Collider Collider => _collider;

        public void Bind(ICionaPose pose, Mesh[] tail, Collider hitbox)
        {
            _pose = pose;
            _tail = tail;
            _collider = hitbox;
            _parts = GetComponentsInChildren<MeshFilter>();
            _rest = new Vector3[tail.Length][];
            _bent = new Vector3[tail.Length][];
            _restNormals = new Vector3[tail.Length][];
            _normals = new Vector3[tail.Length][];
            for (var i = 0; i < tail.Length; i++)
            {
                _rest[i] = tail[i].vertices;
                _bent[i] = new Vector3[_rest[i].Length];
                _restNormals[i] = tail[i].normals;
                _normals[i] = new Vector3[_rest[i].Length];
                tail[i].MarkDynamic();
            }

            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            Bend();
            for (var m = 0; m < _tail.Length; m++)
            {
                var rest = _rest[m];
                for (var i = 0; i < rest.Length; i++)
                {
                    var v = rest[i];
                    var n = _restNormals[m][i];
                    var s = -v.z / TailLength * Joints;
                    if (s <= 0f)
                    {
                        _bent[m][i] = v;
                        _normals[m][i] = n;
                        continue;
                    }

                    var k = Mathf.Min((int)s, Joints - 1);
                    var t = s - k;
                    var at = Vector2.LerpUnclamped(_line[k], _line[k + 1], t);
                    var side = Vector2.Lerp(_across[k], _across[k + 1], Mathf.Clamp01(t)).normalized;
                    _bent[m][i] = new Vector3(at.x + side.x * v.x, v.y, at.y + side.y * v.x);
                    // The tail's own axis runs along -Z; what pointed that way now points along the bent line.
                    _normals[m][i] = new Vector3(side.x * n.x + side.y * -n.z, n.y, side.y * n.x + side.x * n.z);
                }

                _tail[m].vertices = _bent[m];
                _tail[m].normals = _normals[m];
                _tail[m].RecalculateBounds();
            }
        }

        public void AppendShapes(List<DrawnShape> shapes)
        {
            foreach (var part in _parts) shapes.Add(new DrawnShape(part.sharedMesh, part.transform.localToWorldMatrix));
        }

        public void Dispose()
        {
            foreach (var mesh in _tail) mesh.SafeDestroy();
            if (this == null) return;
            gameObject.SafeDestroy();
        }

        // The middle line of the tail, of constant length, from its curvature: a steady bend to one side and a wave that
        // travels to the tip as the tail beats.
        private void Bend()
        {
            var step = TailLength / Joints;
            var angle = 0f;
            var at = Vector2.zero;
            for (var i = 0; i <= Joints; i++)
            {
                var s = (float)i / Joints;
                _line[i] = at;
                _across[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var wave = _pose.Beat * Mathf.Sin(_pose.BeatPhase - s * WavesOnTail * Mathf.PI * 2f);
                angle += (_pose.Lean + wave) * (0.35f + 1.3f * s) / Joints;
                at += new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * step;
            }
        }
    }
}
