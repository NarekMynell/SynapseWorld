using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // An egg on the ground: its number, which no other egg has, where it lies and whether a male fathered it.
    internal readonly struct LaidEgg
    {
        public LaidEgg(int number, Vector3 position, bool isSired)
        {
            Number = number;
            Position = position;
            IsSired = isSired;
        }

        public int Number { get; }

        public Vector3 Position { get; }

        public bool IsSired { get; }
    }
}
