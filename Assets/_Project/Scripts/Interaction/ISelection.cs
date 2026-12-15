using System;
using SynapseWorld.Organisms;

namespace SynapseWorld.Interaction
{
    public interface ISelection
    {
        event Action Changed;

        IOrganism Selected { get; }

        IOrganism Hovered { get; }

        void Select(IOrganism organism);

        void Hover(IOrganism organism);
    }
}
