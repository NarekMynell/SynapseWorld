using SynapseWorld.Organisms;

namespace SynapseWorld.Interaction
{
    internal interface ICameraLens
    {
        // Sharpens the picture at a distance, and clears what hides the animal that is watched. When none is, only what
        // touches the lens is cleared.
        void Look(IOrganism watched, float distance, float seconds);
    }
}
