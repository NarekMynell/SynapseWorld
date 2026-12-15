using SynapseWorld.Interaction;
using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Views
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class UiRoot : MonoBehaviour, IUiRoot, IPointerBlocker
    {
        [SerializeField] private UIDocument _document;

        public VisualElement Root => _document.rootVisualElement;

        // Anything pickable other than the transparent full-screen root blocks the scene underneath.
        public bool IsOverInterface(Vector2 screenPosition)
        {
            var panel = _document.rootVisualElement?.panel;
            if (panel == null) return false;
            var position = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            var picked = panel.Pick(position);
            return picked != null && picked != _document.rootVisualElement && picked.pickingMode == PickingMode.Position && !picked.ClassListContains("sw-passthrough");
        }

    }
}
