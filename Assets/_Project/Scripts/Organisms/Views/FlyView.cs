using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Views
{
    // Places the fly's body and poses each leg from hip to the simulated foot: the coxa hangs from the thorax, femur
    // and tibia fold at the knee, and the tarsus comes down to the surface and runs along it to the foot. Every segment
    // keeps its measured length; the leg reaches its foot by bending, not by stretching.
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
                var tarsus = FlyAnatomy.Tarsus(leg);
                var hip = transform.TransformPoint(FlyAnatomy.Hip(leg));
                var foot = feet[leg];
                if (_pose.Grooming > 0.01f && leg % 3 == 0)
                {
                    // Front legs come up and rub along the antennae.
                    var rub = Mathf.Sin(_pose.Time * 22f + (leg < 3 ? 0f : 1.6f)) * 0.09f;
                    var raised = transform.TransformPoint(new Vector3(0.12f * side + rub * side, 0.06f + rub, 1.06f));
                    foot = Vector3.Lerp(foot, raised, _pose.Grooming);
                }

                var toFoot = foot - hip;
                var along = Vector3.ProjectOnPlane(toFoot, up);
                var reach = along.sqrMagnitude > 1e-6f ? along.normalized : outward;

                // The coxa points down and a little toward the foot; the tarsus runs the last stretch along the surface.
                var coxaEnd = hip + (reach * 0.45f - up * 0.9f).normalized * FlyAnatomy.Coxa(leg);
                // Standing, the tarsus meets the surface at a low angle; with the foot close in, it stands steeper.
                var ankle = foot + (up * 0.4f - reach * 0.92f).normalized * tarsus;
                var knee = SolveKnee(coxaEnd, ankle, FlyAnatomy.Femur(leg), FlyAnatomy.Tibia(leg), (up * 1.6f + outward * 0.5f).normalized);
                var heel = knee + (ankle - knee).normalized * FlyAnatomy.Tibia(leg);
                Place(_coxae[leg], hip, coxaEnd, rotation);
                Place(_femurs[leg], coxaEnd, knee, rotation);
                Place(_tibiae[leg], knee, heel, rotation);
                Place(_tarsi[leg], heel, heel + (foot - heel).normalized * tarsus, rotation);
            }

            if (_pose.Flying)
            {
                var stroke = Mathf.Sin(_pose.Time * 2f * Mathf.PI * WingbeatShown) * 68f;
                _leftWing.localRotation = Quaternion.Euler(0f, -92f + stroke * 0.25f, -stroke);
                _rightWing.localRotation = Quaternion.Euler(0f, 92f - stroke * 0.25f, stroke);
            }
            else
            {
                // At rest the wings lie back over the abdomen, one over the other, each tilted down to its own side.
                _leftWing.localRotation = Quaternion.LookRotation(new Vector3(0.13f, 0.10f, -1f), new Vector3(-0.3f, 1f, 0.1f));
                _rightWing.localRotation = Quaternion.LookRotation(new Vector3(-0.13f, 0.125f, -1f), new Vector3(0.3f, 1f, 0.1f));
            }

            // Scanned folded: the rostrum points back under the head and the haustellum forward again. Extending, the
            // rostrum swings down and the haustellum unfolds until both point at the ground.
            var e = Mathf.SmoothStep(0f, 1f, _pose.Proboscis);
            _rostrum.localRotation = Quaternion.AngleAxis(Mathf.Lerp(0f, -104f, e), Vector3.right);
            _haustellum.localRotation = Quaternion.AngleAxis(Mathf.Lerp(0f, 190f, e), Vector3.right);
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

        // A segment hangs along its own -Y from its upper joint, with its front toward the front of the body.
        private static void Place(Transform segment, Vector3 from, Vector3 to, Quaternion body)
        {
            var along = from - to;
            if (along.sqrMagnitude < 1e-10f) return;
            along.Normalize();
            var front = Vector3.ProjectOnPlane(body * Vector3.forward, along);
            if (front.sqrMagnitude < 1e-4f) front = Vector3.ProjectOnPlane(body * Vector3.up, along);
            segment.SetPositionAndRotation(from, Quaternion.LookRotation(front.normalized, along));
        }
    }
}
