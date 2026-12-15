using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal interface IPlacementPreview
    {
        bool Dragging { get; }

        void Preview(bool has, bool valid, Vector3 point);
    }
}
