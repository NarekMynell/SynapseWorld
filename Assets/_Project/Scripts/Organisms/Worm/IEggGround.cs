using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The ground as a place where eggs are laid and lie.
    internal interface IEggGround
    {
        int Count { get; }

        // Puts an egg down at a place, its long axis along the given level direction: fertilised so many seconds ago,
        // by a male's sperm or her own, and one of the brood of the mother this number stands for.
        void Lay(Vector3 position, Vector3 along, float age, bool sired, int brood);

        // Takes the eggs of one brood a time on.
        void Age(int brood, float seconds);
    }
}
