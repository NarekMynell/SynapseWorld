using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;

namespace SynapseWorld.Interaction
{
    // Bringing an animal a mate with one click, and watching the two.
    public interface IPairing
    {
        // What would be brought, or null when there is nothing to bring.
        SpeciesDefinition MateFor(IOrganism animal);

        void BringMate(IOrganism animal);
    }
}
