using System;
using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Messages;

namespace SynapseWorld.Interaction
{
    internal sealed class Selection : ISelection, IDisposable
    {
        private readonly IDisposable _subscription;

        public Selection(ISubscriber<OrganismRemoved> removed)
        {
            _subscription = removed.Subscribe(message =>
            {
                if (message.Organism == Selected) Clear();
                if (message.Organism == Hovered) Hovered = null;
            });
        }

        public event Action Changed;

        public IOrganism Selected { get; private set; }

        public IHabitatProp SelectedThing { get; private set; }

        public IOrganism Hovered { get; private set; }

        public IHabitatProp HoveredThing { get; private set; }

        public void Select(IOrganism organism) => Set(organism, null);

        public void Select(IHabitatProp thing) => Set(null, thing);

        public void Clear() => Set(null, null);

        public void Hover(IOrganism organism, IHabitatProp thing)
        {
            Hovered = organism;
            HoveredThing = organism == null ? thing : null;
        }

        public void Dispose() => _subscription.Dispose();

        private void Set(IOrganism organism, IHabitatProp thing)
        {
            if (Selected == organism && SelectedThing == thing) return;
            Selected = organism;
            SelectedThing = thing;
            Changed?.Invoke();
        }
    }
}
