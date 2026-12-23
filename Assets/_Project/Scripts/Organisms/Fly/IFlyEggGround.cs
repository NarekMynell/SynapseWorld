using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The food as a place where flies' eggs are laid and lie.
    internal interface IFlyEggGround
    {
        int Count { get; }

        // Puts an egg down at a place, half in the food, its long axis along the given level direction.
        void Lay(Vector3 position, Vector3 along, bool fertilised);
    }
}
