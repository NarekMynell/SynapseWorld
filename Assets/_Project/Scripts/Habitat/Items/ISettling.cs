using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.Habitat.Items
{
    internal interface ISettling
    {
        // Lets everything that was strewn about fall to where it would lie, before anyone looks, and reports how far
        // it is, 0 to 1.
        UniTask SettleAsync(IProgress<float> progress, CancellationToken cancellationToken);
    }
}
