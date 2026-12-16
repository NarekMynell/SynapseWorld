using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // Places the fly's body and poses each leg from hip to the simulated foot: the coxa hangs from the thorax, femur
    // and tibia fold at the knee, and the tarsus lies along the surface to the foot.
    [DisallowMultipleComponent]
    public sealed class FlyView : MonoBehaviour, IOrganismView
    {
        private const float WingbeatShown = 34f;

        private IFlyPose _pose;
        private Transform[] _coxae;
        private Transform[] _femurs;
        private Transform[] _tibiae;
        private Transform[] _tarsi;
        private Transform _leftWing;
        private Transform _rightWing;
        private Transform _rostrum;
        private Transform _haustellum;
        private Collider _collider;

        private MeshFilter[] _parts;

        public Collider Collider => _collider;

        public void Bind(IFlyPose pose, Transform[] coxae, Transform[] femurs, Transform[] tibiae, Transform[] tarsi, Transform leftWing, Transform rightWing,
            Transform rostrum, Transform haustellum, Collider hitbox)
        {
            _pose = pose;
            _coxae = coxae;
            _femurs = femurs;
            _tibiae = tibiae;
            _tarsi = tarsi;
            _leftWing = leftWing;
            _rightWing = rightWing;
            _rostrum = rostrum;
            _haustellum = haustellum;
            _collider = hitbox;
            _parts = GetComponentsInChildren<MeshFilter>();
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            var rotation = _pose.Rotation;
            var up = rotation * Vector3.up;
            var feet = _pose.Feet;
            for (var leg = 0; leg < 6; leg++)
            {
                var side = leg < 3 ? -1f : 1f;
                var outward = rotation * new Vector3(side, 0f, 0f);
                var hip = transform.TransformPoint(FlyAnatomy.Hip(leg));
                var foot = feet[leg];
                if (_pose.Grooming > 0.01f && leg % 3 == 0)
                {
                    // Front legs come up and rub along the antennae.
                    var rub = Mathf.Sin(_pose.Time * 22f + (leg < 3 ? 0f : 1.6f)) * 0.09f;
                    var raised = transform.TransformPoint(new Vector3(0.14f * side + rub * side, 0.12f + rub, 1.24f));
                    foot = Vector3.Lerp(foot, raised, _pose.Grooming);
                }

                var toFoot = foot - hip;
                var along = Vector3.ProjectOnPlane(toFoot, up);
                var reach = along.sqrMagnitude > 1e-6f ? along.normalized : outward;

                // The coxa points down and a little toward the foot; the tarsus runs the last stretch along the surface.
                var coxaEnd = hip + (reach * 0.45f - up * 0.9f).normalized * FlyAnatomy.CoxaLength;
                var ankle = foot + up * 0.14f - reach * (FlyAnatomy.TarsusLength * 0.72f);
                var knee = SolveKnee(coxaEnd, ankle, FlyAnatomy.FemurLength, FlyAnatomy.TibiaLength, (up * 1.6f + outward * 0.5f).normalized);
                Place(_coxae[leg], hip, coxaEnd, 0.075f);
                Place(_femurs[leg], coxaEnd, knee, 0.062f);
                Place(_tibiae[leg], knee, ankle, 0.04f);
                Place(_tarsi[leg], ankle, foot, 0.026f);
            }

            if (_pose.Flying)
            {
                var stroke = Mathf.Sin(_pose.Time * 2f * Mathf.PI * WingbeatShown) * 68f;
                _leftWing.localRotation = Quaternion.Euler(0f, -92f + stroke * 0.25f, -stroke);
                _rightWing.localRotation = Quaternion.Euler(0f, 92f - stroke * 0.25f, stroke);
            }
            else
            {
                // At rest the wings lie flat over the abdomen, one over the other.
                _leftWing.localRotation = Quaternion.Euler(-7f, -175f, -3f);
                _rightWing.localRotation = Quaternion.Euler(-8f, 175f, 3f);
            }

            // Folded, the proboscis is tucked under the head; extended, rostrum and haustellum straighten downward.
            var e = Mathf.SmoothStep(0f, 1f, _pose.Proboscis);
            _rostrum.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 78f, e), 0f, 0f);
            _haustellum.localRotation = Quaternion.Euler(Mathf.Lerp(-150f, 12f, e), 0f, 0f);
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

        private static Vector3 SolveKnee(Vector3 from, Vector3 to, float upper, float lower, Vector3 bend)
        {
            var span = to - from;
            var distance = Mathf.Clamp(span.magnitude, Mathf.Abs(upper - lower) + 1e-3f, upper + lower - 1e-3f);
            var direction = span.sqrMagnitude > 1e-8f ? span.normalized : Vector3.down;
            var cos = (upper * upper + distance * distance - lower * lower) / (2f * upper * distance);
            var angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            var side = bend - direction * Vector3.Dot(bend, direction);
            side = side.sqrMagnitude > 1e-8f ? side.normalized : Vector3.up;
            return from + direction * (upper * Mathf.Cos(angle)) + side * (upper * Mathf.Sin(angle));
        }

        private static void Place(Transform segment, Vector3 from, Vector3 to, float radius)
        {
            var delta = to - from;
            segment.SetPositionAndRotation(from, delta.sqrMagnitude > 1e-10f ? Quaternion.LookRotation(delta) : Quaternion.identity);
            segment.localScale = new Vector3(radius, radius, delta.magnitude);
        }
    }
}
