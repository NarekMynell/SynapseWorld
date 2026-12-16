using SynapseWorld.Habitat;
using SynapseWorld.Organisms;

namespace SynapseWorld.Interaction
{
    // Taking an animal or a substance out of the tank. Stones, twigs and leaves belong to the tank and stay.
    public interface IRemoval
    {
        bool CanRemove(IHabitatProp thing);

        void Remove(IOrganism organism);

        void Remove(IHabitatProp thing);
    }
}
