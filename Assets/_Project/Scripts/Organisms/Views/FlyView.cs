using SynapseWorld.Core.Extensions;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // Places the fly's body and solves each leg as a two-segment chain from hip to the simulated foot.
    [DisallowMultipleComponent]
    public sealed class FlyView : MonoBehaviour, IOrganismView
    {
        private IFlyPose _pose;
        private Transform[] _femurs;
        private Transform[] _tibiae;
        private Transform _leftWing;
        private Transform _rightWing;
        private Transform _proboscis;
        private Collider _collider;

        public Collider Collider => _collider;

        public void Bind(IFlyPose pose, Transform[] femurs, Transform[] tibiae, Transform leftWing, Transform rightWing, Transform proboscis, Collider hitbox)
        {
            _pose = pose;
            _femurs = femurs;
            _tibiae = tibiae;
            _leftWing = leftWing;
            _rightWing = rightWing;
            _proboscis = proboscis;
            _collider = hitbox;
            Present();
        }

        public void Present()
        {
            transform.SetPositionAndRotation(_pose.Position, _pose.Rotation);
            var up = _pose.Rotation * Vector3.up;
            var feet = _pose.Feet;
            for (var leg = 0; leg < 6; leg++)
            {
                var hip = transform.TransformPoint(FlyAnatomy.Hip(leg));
                var foot = feet[leg];
                if (_pose.Grooming > 0.5f && leg % 3 == 0)
                {
                    var rub = Mathf.Sin(_pose.Time * 18f + (leg < 3 ? 0f : 1.5f)) * 0.12f;
                    foot = transform.TransformPoint(new Vector3((leg < 3 ? -0.18f : 0.18f) + rub, 0.05f, 1.05f));
                }

                var outward = (leg < 3 ? -1f : 1f) * (_pose.Rotation * Vector3.right);
                var knee = SolveKnee(hip, foot, FlyAnatomy.FemurLength, FlyAnatomy.TibiaLength + FlyAnatomy.TarsusLength * 0.6f, (up * 1.4f + outward).normalized);
                Place(_femurs[leg], hip, knee, 0.055f);
                Place(_tibiae[leg], knee, foot, 0.035f);
            }

            if (_pose.Flying)
            {
                var stroke = Mathf.Sin(_pose.Time * 2f * Mathf.PI * 32f) * 65f;
                _leftWing.localRotation = Quaternion.Euler(0f, -95f + stroke * 0.3f, -stroke);
                _rightWing.localRotation = Quaternion.Euler(0f, 95f - stroke * 0.3f, stroke);
            }
            else
            {
                _leftWing.localRotation = Quaternion.Euler(-4f, -168f, -6f);
                _rightWing.localRotation = Quaternion.Euler(-4f, 168f, 6f);
            }

            _proboscis.localScale = new Vector3(1f, 1f, Mathf.Lerp(0.25f, 1f, _pose.Proboscis));
        }

        public void Dispose()
        {
            if (this == null) return;
            gameObject.SafeDestroy();
        }

        private static Vector3 SolveKnee(Vector3 hip, Vector3 foot, float upper, float lower, Vector3 bend)
        {
            var toFoot = foot - hip;
            var distance = Mathf.Clamp(toFoot.magnitude, Mathf.Abs(upper - lower) + 1e-3f, upper + lower - 1e-3f);
            var direction = toFoot.sqrMagnitude > 1e-8f ? toFoot.normalized : Vector3.down;
            var cos = (upper * upper + distance * distance - lower * lower) / (2f * upper * distance);
            var angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            var side = (bend - direction * Vector3.Dot(bend, direction)).normalized;
            return hip + direction * (upper * Mathf.Cos(angle)) + side * (upper * Mathf.Sin(angle));
        }

        private static void Place(Transform segment, Vector3 from, Vector3 to, float radius)
        {
            var delta = to - from;
            segment.SetPositionAndRotation(from, delta.sqrMagnitude > 1e-10f ? Quaternion.LookRotation(delta) : Quaternion.identity);
            segment.localScale = new Vector3(radius, radius, delta.magnitude);
        }
    }
}
