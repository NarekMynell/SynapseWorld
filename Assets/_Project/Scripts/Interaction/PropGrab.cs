using SynapseWorld.Habitat;

namespace SynapseWorld.Interaction
{
    internal sealed class PropGrab : IPropGrab, IPropGrabControl
    {
        public IHabitatProp Hovered { get; private set; }

        public IHabitatProp Held { get; private set; }

        public void Hover(IHabitatProp prop) => Hovered = prop;

        public void Hold(IHabitatProp prop) => Held = prop;
    }
}
