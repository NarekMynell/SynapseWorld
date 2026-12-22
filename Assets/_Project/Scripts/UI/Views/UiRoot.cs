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

        // A finger needs targets about twice as large as a pointer does: on a phone the interface is drawn at that scale.
        private void Awake()
        {
            if (Application.isMobilePlatform && _document != null && _document.panelSettings != null) _document.panelSettings.referenceResolution = new Vector2Int(900, 506);
        }

        public VisualElement Root => _document.rootVisualElement;

        public bool IsCovered { get; set; }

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
