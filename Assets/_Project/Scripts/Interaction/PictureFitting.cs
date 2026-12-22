using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Draws the picture as finely as the graphics card keeps up with. The interface over it always has the screen's own
    // resolution.
    internal sealed class PictureFitting : IAsyncStartable, IDisposable
    {
        private const float Coarsest = 0.5f;

        private readonly IPictureResolution _resolution;
        private readonly IViewport _viewport;
        private UniversalRenderPipelineAsset _pipeline;
        private float _full;

        public PictureFitting(IPictureResolution resolution, IViewport viewport)
        {
            _resolution = resolution;
            _viewport = viewport;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            // In the editor other windows share the graphics card, and pictures are compared pixel by pixel.
            if (Application.isEditor) return;
            await UniTask.WaitUntil(_viewport, view => view.Shown, cancellationToken: cancellation);
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _full = _pipeline.renderScale;

            await UniTask.Yield(PlayerLoopTiming.Initialization, cancellation);
            var begun = Time.realtimeSinceStartupAsDouble;
            while (true)
            {
                await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate, cancellation);
                var done = Time.realtimeSinceStartupAsDouble;
                await UniTask.Yield(PlayerLoopTiming.Initialization, cancellation);
                var next = Time.realtimeSinceStartupAsDouble;
                _resolution.Account((float)(next - begun), (float)(done - begun));
                begun = next;

                var scale = Mathf.Max(_full * _resolution.Share, Mathf.Min(Coarsest, _full));
                if (!Mathf.Approximately(scale, _pipeline.renderScale)) _pipeline.renderScale = scale;
            }
        }

        // The pipeline's settings are an asset: it is left as it was found.
        public void Dispose()
        {
            if (_pipeline != null) _pipeline.renderScale = _full;
        }
    }
}
