using System.Collections.Generic;

namespace SynapseWorld.Habitat.Items
{
    internal interface IKnownRest
    {
        // Lays the things down the way they are known to come to rest. False when that is not known of these things: they
        // have to fall.
        bool TryLay(IReadOnlyList<ILooseBody> things);

        // They have fallen, and it is known now; the editor writes it down for the next time.
        void Learn(IReadOnlyList<ILooseBody> things);
    }
}
