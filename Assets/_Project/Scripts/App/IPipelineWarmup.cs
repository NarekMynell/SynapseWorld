using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.App
{
    internal interface IPipelineWarmup
    {
        // Makes every pipeline the tank is ever drawn with, a few in each frame.
        UniTask MakeAsync(CancellationToken cancellation);
    }
}
