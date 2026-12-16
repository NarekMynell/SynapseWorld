using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SynapseWorld.Interaction
{
    // A macro lens with the aperture chosen for the subject: the depth that stays sharp is a fixed fraction of the
    // distance at any magnification. From across the tank everything is sharp.
    internal sealed class CameraLens : ICameraLens
    {
        private const float AnimalBlur = 0.6f;
        private const float PlaceBlur = 0.3f;
        private const float FullBelow = 25f;
        private const float NoneAbove = 160f;
        private const float FocusSeconds = 0.12f;
        private static readonly int SubjectId = Shader.PropertyToID("_SW_Subject");
        private static readonly int NearFadeId = Shader.PropertyToID("_SW_NearFade");

        private readonly Camera _camera;
        private readonly DepthOfField _depthOfField;
        private float _focus;
        private float _strength;

        public CameraLens(Camera camera, Volume volume)
        {
            _camera = camera;
            if (volume != null && volume.profile != null && volume.profile.TryGet(out DepthOfField dof)) _depthOfField = dof;
        }

        public void Look(Vector3 subject, float subjectRadius, float distance, float seconds)
        {
            _camera.nearClipPlane = Mathf.Clamp(distance * 0.02f, 0.003f, 2f);
            _camera.farClipPlane = Mathf.Max(900f, distance * 30f);

            // Whatever would brush the lens dissolves before it fills the picture, so the camera never looks at the
            // inside of a stone or a leaf. In front of an animal the cleared space reaches further.
            var animal = subjectRadius > 0f;
            Shader.SetGlobalVector(NearFadeId, animal ? new Vector4(distance * 0.1f, distance * 0.3f, 0f, 0f) : new Vector4(distance * 0.03f, distance * 0.09f, 0f, 0f));
            Shader.SetGlobalVector(SubjectId, animal ? new Vector4(subject.x, subject.y, subject.z, subjectRadius) : Vector4.zero);

            if (_depthOfField == null) return;
            var wanted = (animal ? AnimalBlur : PlaceBlur) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(FullBelow, NoneAbove, distance));
            var k = seconds <= 0f ? 1f : 1f - Mathf.Exp(-seconds / FocusSeconds);
            _strength = Mathf.Lerp(_strength, wanted, k);
            _focus = _focus <= 0f ? distance : Mathf.Exp(Mathf.Lerp(Mathf.Log(_focus), Mathf.Log(Mathf.Max(distance, 0.05f)), k));
            _depthOfField.active = _strength > 0.02f;
            if (!_depthOfField.active) return;

            // URP computes blur = (1 - focus / depth) * A * F / (P - F), with F the focal length in metres and A the
            // focal length over the f-number, in millimetres. Solve for the lens that gives the wanted strength.
            var fNumber = Mathf.Clamp(90f / (_strength * _focus), 1f, 32f);
            var kn = _strength * fNumber;
            var focal = Mathf.Clamp((-kn + Mathf.Sqrt(kn * kn + 4000f * kn * _focus)) * 0.5f, 1f, 300f);
            _depthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            _depthOfField.focusDistance.Override(_focus);
            _depthOfField.focalLength.Override(focal);
            _depthOfField.aperture.Override(fNumber);
        }
    }
}
