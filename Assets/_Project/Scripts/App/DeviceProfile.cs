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
#if UNITY_WEBGL && !UNITY_EDITOR
            // Nothing is typed here. Ready to bring up a phone's keyboard, the engine draws a frame inside every touch,
            // from where it may not wait for the graphics card, and the browser puts up an error (6000.7.0f1).
            WebGLInput.mobileKeyboardSupport = false;
#endif
            if (!Application.isMobilePlatform) return;
            if (!(QualityRenderPipeline() is UniversalRenderPipelineAsset asset)) return;
            asset.renderScale = PhoneRenderScale;
            asset.msaaSampleCount = 1;
        }

        private static UnityEngine.Rendering.RenderPipelineAsset QualityRenderPipeline() => UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
    }
}
