using System;
using MessagePipe;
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
                if (message.Organism == Selected) Select(null);
                if (message.Organism == Hovered) Hovered = null;
            });
        }

        public event Action Changed;

        public IOrganism Selected { get; private set; }

        public IOrganism Hovered { get; private set; }

        public void Select(IOrganism organism)
        {
            if (Selected == organism) return;
            Selected = organism;
            Changed?.Invoke();
        }

        public void Hover(IOrganism organism) => Hovered = organism;

        public void Dispose() => _subscription.Dispose();
    }
}
