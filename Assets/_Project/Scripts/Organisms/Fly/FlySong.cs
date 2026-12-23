using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    public readonly struct FlySong
    {
        public FlySong(int singer, Vector3 position, float carrier, bool pulsed)
        {
            Singer = singer;
            Position = position;
            Carrier = carrier;
            Pulsed = pulsed;
        }

        // The same number for the same fly as long as it lives.
        public int Singer { get; }

        public Vector3 Position { get; }

        // Hz.
        public float Carrier { get; }

        // Pulse song: short pulses 35 ms apart. Otherwise the hum of sine song.
        public bool Pulsed { get; }
    }
}
