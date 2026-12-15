using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    // Putting animals into the habitat: armed by a click on a species card, or dragged from it.
    public interface IPlacement
    {
        SpeciesDefinition Armed { get; }

        bool HasPreview { get; }

        bool PreviewValid { get; }

        Vector3 PreviewPoint { get; }

        void Arm(SpeciesDefinition species, bool dragging);

        void Cancel();
    }
}
