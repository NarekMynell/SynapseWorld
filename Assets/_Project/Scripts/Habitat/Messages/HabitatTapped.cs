using UnityEngine;

namespace SynapseWorld.Habitat.Messages
{
    public readonly struct HabitatTapped
    {
        public HabitatTapped(Vector3 position, float strength, bool onGlass)
        {
            Position = position;
            Strength = strength;
            OnGlass = onGlass;
        }

        public Vector3 Position { get; }

        public float Strength { get; }

        public bool OnGlass { get; }
    }
}
