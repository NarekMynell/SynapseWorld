using System;

namespace SynapseWorld.Habitat.Items
{
    internal interface IOwnedHabitatItem : IHabitatItem, IDisposable
    {
        IHabitatItemView View { get; }
    }
}
