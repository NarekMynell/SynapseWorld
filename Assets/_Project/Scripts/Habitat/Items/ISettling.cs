using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.Habitat.Items
{
    internal interface ISettling
    {
        // Brings everything that was strewn about to where it would lie, before anyone looks: at once when that is known,
        // and otherwise by letting it fall, reporting how far it is, 0 to 1.
        UniTask SettleAsync(IProgress<float> progress, CancellationToken cancellationToken);
    }
}
