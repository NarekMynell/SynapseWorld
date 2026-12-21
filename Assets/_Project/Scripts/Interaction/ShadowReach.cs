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
        // Shadow distance for each millimetre between the lens and what it looks at, and the least it is set to, mm.
        private const float PerDistance = 40f;
        private const float Least = 30f;
        private const float Step = 0.02f;

        private readonly ICameraRig _rig;
        private readonly UniversalRenderPipelineAsset _pipeline;
        private readonly float _full;
        private float _set;

        public ShadowReach(ICameraRig rig)
        {
            _rig = rig;
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            _full = _pipeline != null ? _pipeline.shadowDistance : 0f;
            _set = _full;
        }

        public void LateTick()
        {
            if (_pipeline == null) return;
            var wanted = Mathf.Clamp(_rig.Distance * PerDistance, Mathf.Min(Least, _full), _full);
            if (Mathf.Abs(wanted - _set) <= _set * Step) return;
            _set = wanted;
            _pipeline.shadowDistance = wanted;
        }

        // The pipeline's settings are an asset: it is left as it was found.
        public void Dispose()
        {
            if (_pipeline != null) _pipeline.shadowDistance = _full;
        }
    }
}
