using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // Screen regions; presenters fill one each.
    public interface IUiLayout
    {
        VisualElement Root { get; }

        VisualElement TopBar { get; }

        // The part of the screen the tank is seen through.
        VisualElement Viewport { get; }

        // The four subjects at the left edge of the view.
        VisualElement Dock { get; }

        // Opens beside the dock with the subject that was chosen.
        VisualElement Flyout { get; }

        // Right-hand panel about the selected animal; hidden while none is.
        VisualElement Inspector { get; }

        // At the top of the view: what is in the hand, or which animal the view follows, and the way out of it.
        VisualElement Strip { get; }

        // At the foot of the view, beside an open page: how to read the picture.
        VisualElement Corner { get; }

        VisualElement Toasts { get; }

        // Drawn over the view; never takes the pointer.
        VisualElement Overlay { get; }

        VisualElement Status { get; }
    }
}
