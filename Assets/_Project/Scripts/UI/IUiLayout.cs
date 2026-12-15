using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // Screen regions; presenters fill one each.
    public interface IUiLayout
    {
        VisualElement Root { get; }

        VisualElement TopBar { get; }

        // Left panel: the animals in the tank.
        VisualElement Side { get; }

        VisualElement Inspector { get; }

        // The part of the screen the tank is seen through, between the panels.
        VisualElement Viewport { get; }

        VisualElement ToolRail { get; }

        VisualElement Options { get; }

        VisualElement Toasts { get; }

        // Marks drawn over the view; never takes the pointer.
        VisualElement Overlay { get; }

        VisualElement Status { get; }

        bool PanelsShown { get; }

        void ShowPanels(bool shown);
    }
}
