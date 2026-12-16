using UnityEngine;

namespace SynapseWorld.Organisms.Ciona
{
    public interface ICionaPose
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        // Amplitude of the swimming wave of the tail, radians over its length; zero at rest.
        float Beat { get; }

        // Phase of that wave, radians.
        float BeatPhase { get; }

        // Steady bend of the tail, radians over its length; positive to the right.
        float Lean { get; }
    }
}
