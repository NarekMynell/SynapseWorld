using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.Habitat
{
    public interface IHabitatBuilder
    {
        UniTask BuildAsync(CancellationToken cancellationToken);
    }
}
