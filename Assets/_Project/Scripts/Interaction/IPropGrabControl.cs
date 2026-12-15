using SynapseWorld.Habitat;

namespace SynapseWorld.Interaction
{
    internal interface IPropGrabControl
    {
        void Hover(IHabitatProp prop);

        void Hold(IHabitatProp prop);
    }
}
