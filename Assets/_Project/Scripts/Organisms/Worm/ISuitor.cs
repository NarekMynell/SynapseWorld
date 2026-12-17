using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // A male. He is shown the worms around him, of either sex; which of them is a hermaphrodite his sense organs find out.
    internal interface ISuitor
    {
        Vector3 Position { get; }

        // The mate he is joined to, or null.
        IMate Partner { get; }

        void Meet(IReadOnlyList<IWormBody> worms);
    }
}
