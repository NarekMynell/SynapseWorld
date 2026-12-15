using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal sealed class Placement : IPlacement, IPlacementPreview
    {
        public SpeciesDefinition Armed { get; private set; }

        public bool Dragging { get; private set; }

        public bool HasPreview { get; private set; }

        public bool PreviewValid { get; private set; }

        public Vector3 PreviewPoint { get; private set; }

        public void Arm(SpeciesDefinition species, bool dragging)
        {
            Armed = species;
            Dragging = dragging;
        }

        public void Cancel()
        {
            Armed = null;
            Dragging = false;
            HasPreview = false;
        }

        public void Preview(bool has, bool valid, Vector3 point)
        {
            HasPreview = has;
            PreviewValid = valid;
            PreviewPoint = point;
        }
    }
}
