using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.App
{
    // A phone or tablet draws the same tank at a lower resolution and without multisampling,
    // the simulation itself is the same. The browser tab already caps the device pixel ratio.
    internal sealed class DeviceProfile : IInitializable
    {
        private const float PhoneRenderScale = 0.7f;

        public void Initialize()
        {
            if (!Application.isMobilePlatform) return;
            if (!(QualityRenderPipeline() is UniversalRenderPipelineAsset asset)) return;
            asset.renderScale = PhoneRenderScale;
            asset.msaaSampleCount = 1;
        }

        private static UnityEngine.Rendering.RenderPipelineAsset QualityRenderPipeline() => UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
    }
}
