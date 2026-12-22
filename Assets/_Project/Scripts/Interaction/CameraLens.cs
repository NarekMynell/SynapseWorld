using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SynapseWorld.Interaction
{
    // A macro lens with the aperture chosen for the subject: the depth that stays sharp is a fixed fraction of the
    // distance at any magnification. From across the tank everything is sharp.
    // Ambient occlusion reaches a fraction of a millimetre. Where that is under two pixels of the picture it changes
    // none of them, yet has the whole scene drawn a second time for its depth and normals: it is asked for only from
    // where it shows.
    internal sealed class CameraLens : ICameraLens
    {
        private const float AnimalBlur = 0.6f;
        private const float PlaceBlur = 0.3f;
        private const float FullBelow = 25f;
        private const float NoneAbove = 160f;
        private const float FocusSeconds = 0.12f;
        // Pixels the reach of the occlusion covers at which it is asked for, and under which it no longer is.
        private const float OcclusionFrom = 2f;
        private const float OcclusionUntil = 1.7f;
        // As many as the shader takes (SWCommon.hlsl).
        private const int BodyPoints = 13;
        private static readonly int SubjectId = Shader.PropertyToID("_SW_Subject");
        private static readonly int BodyId = Shader.PropertyToID("_SW_Body");
        private static readonly int BodySizeId = Shader.PropertyToID("_SW_BodySize");
        private static readonly int NearFadeId = Shader.PropertyToID("_SW_NearFade");

        private readonly Camera _camera;
        private readonly DepthOfField _depthOfField;
        private readonly ScreenSpaceAmbientOcclusionVolumeOverride _noOcclusion;
        private readonly Vector3[] _outline = new Vector3[BodyPoints];
        private readonly Vector4[] _body = new Vector4[BodyPoints];
        private float _occlusionReach;
        private float _focus;
        private float _strength;

        public CameraLens(Camera camera, Volume volume)
        {
            _camera = camera;
            if (volume == null || volume.profile == null) return;
            if (volume.profile.TryGet(out DepthOfField dof)) _depthOfField = dof;

            // A profile that says what occlusion it wants is left alone. Otherwise this one takes it away while it
            // is active, and while it is not the profiles under it decide.
            if (volume.profile.Has<ScreenSpaceAmbientOcclusionVolumeOverride>()) return;
            _noOcclusion = volume.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            _noOcclusion.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
            _noOcclusion.intensity = 0f;
            _noOcclusion.active = false;
        }

        public void Look(IOrganism watched, float distance, float seconds)
        {
            _camera.nearClipPlane = Mathf.Clamp(distance * 0.02f, 0.003f, 2f);
            _camera.farClipPlane = Mathf.Max(900f, distance * 30f);

            // Whatever would brush the lens dissolves before it fills the picture, so the camera never looks at the
            // inside of a stone or a leaf. In front of an animal the cleared space reaches further.
            var animal = watched != null;
            Shader.SetGlobalVector(NearFadeId, animal ? new Vector4(distance * 0.2f, distance * 0.26f, 0f, 0f) : new Vector4(distance * 0.06f, distance * 0.08f, 0f, 0f));
            if (animal) KeepInSight(watched);
            else Shader.SetGlobalVector(SubjectId, Vector4.zero);

            ReachOcclusion(distance);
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

        private void KeepInSight(IOrganism watched)
        {
            var middle = watched.Position;
            Shader.SetGlobalVector(SubjectId, new Vector4(middle.x, middle.y, middle.z, Mathf.Max(0.25f, watched.Species.BodyLength * 0.75f)));
            var count = watched.Outline(_outline);
            for (var i = 0; i < BodyPoints; i++)
            {
                _body[i] = _outline[Mathf.Min(i, count - 1)];
            }

            Shader.SetGlobalVectorArray(BodyId, _body);
            Shader.SetGlobalVector(BodySizeId, new Vector4(Mathf.Min(watched.Girth, watched.Breadth), watched.Breadth, 0f, 0f));
        }

        private void ReachOcclusion(float distance)
        {
            if (_noOcclusion == null) return;
            // The stack holds what the last frame was drawn with, once there has been one: the reach is read while
            // it is the profiles' own.
            if (!_noOcclusion.active)
            {
                var drawn = VolumeManager.instance.stack?.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
                if (drawn == null) return;
                _occlusionReach = drawn.radius;
            }

            var pixels = _occlusionReach * _camera.pixelHeight / (2f * Mathf.Max(distance, 1e-3f) * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            if (_noOcclusion.active ? pixels >= OcclusionFrom : pixels < OcclusionUntil) _noOcclusion.active = !_noOcclusion.active;
        }
    }
}
