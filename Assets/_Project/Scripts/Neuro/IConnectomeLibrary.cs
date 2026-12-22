using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    public interface IConnectomeLibrary
    {
        // Loads Connectomes/<file>.cnx, with its further pieces, once and shares it between every animal of the species.
        UniTask<IConnectome> LoadAsync(string file, CancellationToken cancellationToken);
    }
}
