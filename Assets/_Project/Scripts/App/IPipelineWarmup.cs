using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.App
{
    internal interface IPipelineWarmup
    {
        // Makes every pipeline the tank is ever drawn with, a few in each frame, and reports how far it is, 0 to 1.
        UniTask MakeAsync(IProgress<float> progress, CancellationToken cancellation);
    }
}
