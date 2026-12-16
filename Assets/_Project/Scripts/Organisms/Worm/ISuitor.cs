using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // A male: he is told which hermaphrodite is nearest, so that his sense organs can look for her.
    internal interface ISuitor
    {
        Vector3 Position { get; }

        // The mate he is joined to, or null.
        IMate Partner { get; }

        void Court(IMate nearest);
    }
}
