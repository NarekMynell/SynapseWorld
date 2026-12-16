using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Organisms.Configs;

namespace SynapseWorld.Organisms
{
    // Sets an animal of the other sex down beside one that is in the tank. What the two make of it is their affair.
    public interface IMatchmaker
    {
        // What would be brought, or null when the animal has no counterpart here or no more of them fit in.
        SpeciesDefinition MateFor(IOrganism animal);

        UniTask<IOrganism> BringAsync(IOrganism animal, CancellationToken cancellationToken);
    }
}
