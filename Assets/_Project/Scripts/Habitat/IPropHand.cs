using UnityEngine;

namespace SynapseWorld.Habitat
{
    // The experimenter's hand. A thing that is held moves along the pointer's line of sight to the first place where it
    // fits, so it is never inside anything else, and gravity takes over when it is let go.
    public interface IPropHand
    {
        IHabitatProp Held { get; }

        // False while there is no room for it where the pointer is; let go there, it returns to the last place it had.
        bool Fits { get; }

        void Take(IHabitatProp prop, Ray pointer);

        void Carry(Ray pointer, float seconds);

        // Turns the held thing about the vertical.
        void Turn(float degrees);

        void Release();
    }
}
