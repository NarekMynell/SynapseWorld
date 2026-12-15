using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    public interface IConnectomeLibrary
    {
        // Loads Connectomes/<file>.cnx once and shares it between every animal of the species.
        UniTask<IConnectome> LoadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken);
    }
}
