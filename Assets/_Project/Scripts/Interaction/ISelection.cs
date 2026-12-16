using System;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms;

namespace SynapseWorld.Interaction
{
    // What is picked out and what the pointer is over: one animal or one thing in the tank at a time.
    public interface ISelection
    {
        event Action Changed;

        IOrganism Selected { get; }

        IHabitatProp SelectedThing { get; }

        IOrganism Hovered { get; }

        IHabitatProp HoveredThing { get; }

        void Select(IOrganism organism);

        void Select(IHabitatProp thing);

        void Clear();

        void Hover(IOrganism organism, IHabitatProp thing);
    }
}
