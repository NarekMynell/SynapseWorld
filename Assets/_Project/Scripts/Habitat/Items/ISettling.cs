using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.Habitat.Items
{
    internal interface ISettling
    {
        // Lets everything that was strewn about fall to where it would lie, before anyone looks.
        UniTask SettleAsync(CancellationToken cancellationToken);
    }
}
