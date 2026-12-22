using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.App
{
    // A browser makes a pipeline the first time something is drawn with it and shows no frame until it has: half a
    // second for a clutch of eggs, two for the first look through the macro lens. Which there are a development build
    // writes down (see PipelineTrace); they are made while the tank is being built, by another process of the browser.
    internal sealed class PipelineWarmup : IPipelineWarmup
    {
        private const int PerFrame = 3;

        private readonly GraphicsStateCollection _pipelines;

        public PipelineWarmup(AppConfig config) => _pipelines = config.Pipelines;

        public async UniTask MakeAsync(CancellationToken cancellation)
        {
            // They are written down for one graphics interface, and a phone draws without multisampling: elsewhere
            // than where they were written down none of them would be used.
            if (_pipelines == null || _pipelines.graphicsDeviceType != SystemInfo.graphicsDeviceType || Application.isMobilePlatform) return;
            while (!_pipelines.isWarmedUp)
            {
                var before = _pipelines.completedWarmupCount;
                _pipelines.WarmUpProgressively(PerFrame).Complete();
                if (_pipelines.completedWarmupCount == before) return;
                await UniTask.Yield(cancellation);
            }
        }
    }
}
