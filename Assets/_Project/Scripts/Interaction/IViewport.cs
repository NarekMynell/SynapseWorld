using UnityEngine;

namespace SynapseWorld.Interaction
{
    // The part of the screen the camera draws into, in pixels from the lower left, so nothing is rendered behind the
    // interface's panels and the subject sits in the middle of what is left.
    public interface IViewport
    {
        void SetArea(Rect pixels);

        // While it is not shown the tank is not drawn at all.
        bool Shown { get; set; }
    }
}
