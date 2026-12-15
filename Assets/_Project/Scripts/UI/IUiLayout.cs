using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // Screen regions; presenters fill one each.
    public interface IUiLayout
    {
        VisualElement Root { get; }

        VisualElement TopBar { get; }

        VisualElement Rail { get; }

        VisualElement Inspector { get; }

        VisualElement Dock { get; }

        VisualElement Toasts { get; }

        VisualElement Overlay { get; }
    }
}
