using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Shadows are drawn only as far from the lens as they can be told apart. From across the tank that is all of it;
    // with the lens a few millimetres from an animal the whole shadow map is spent on what is near, so the animal's
    // shadow has an edge instead of steps, and what is far behind it and out of focus goes without.
    internal sealed class ShadowReach : ILateTickable, IDisposable
    {
        // Shadow distance for each millimetre between the lens and what it looks at, and the least and the most of it, mm.
        private const float PerDistance = 40f;
        private const float Least = 30f;
        private const float Most = 700f;
        private const float Step = 0.02f;

        private readonly ICameraRig _rig;
        private readonly UniversalRenderPipelineAsset _pipeline;
        private float _set;

        public ShadowReach(ICameraRig rig)
        {
            _rig = rig;
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            _set = _pipeline != null ? _pipeline.shadowDistance : 0f;
        }

        public void LateTick()
        {
            if (_pipeline == null) return;
            var wanted = Mathf.Clamp(_rig.Distance * PerDistance, Least, Most);
            if (Mathf.Abs(wanted - _set) <= _set * Step) return;
            _set = wanted;
            _pipeline.shadowDistance = wanted;
        }

        // The pipeline's settings are an asset. It is left with the whole reach and not with what was found, which may be
        // the remains of a session that was cut off.
        public void Dispose()
        {
            if (_pipeline != null) _pipeline.shadowDistance = Most;
        }
    }
}
