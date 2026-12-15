using SynapseWorld.Habitat;

namespace SynapseWorld.Interaction
{
    // Loose things in the habitat under the pointer: the one it is over, and the one being carried.
    public interface IPropGrab
    {
        IHabitatProp Hovered { get; }

        IHabitatProp Held { get; }
    }
}
