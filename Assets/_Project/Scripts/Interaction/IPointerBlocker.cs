using UnityEngine;

namespace SynapseWorld.Interaction
{
    // The interface layer answers whether the pointer is over one of its panels.
    public interface IPointerBlocker
    {
        bool IsOverInterface(Vector2 screenPosition);
    }
}
