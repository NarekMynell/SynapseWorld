using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace SynapseWorld.Habitat
{
    public interface IHabitatBuilder
    {
        // Reports how far it is, 0 to 1.
        UniTask BuildAsync(IProgress<float> progress, CancellationToken cancellationToken);
    }
}
