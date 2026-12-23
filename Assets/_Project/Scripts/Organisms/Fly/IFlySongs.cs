using System.Collections.Generic;

namespace SynapseWorld.Organisms.Fly
{
    // The courtship songs being sung in the tank now, for whoever makes them audible.
    public interface IFlySongs
    {
        IReadOnlyList<FlySong> Sung { get; }
    }
}
