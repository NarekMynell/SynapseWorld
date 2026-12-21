using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The ground as a place where eggs are laid and lie.
    internal interface IEggGround
    {
        int Count { get; }

        // Puts an egg down at a place, its long axis along the given level direction.
        void Lay(Vector3 position, Vector3 along);
    }
}
