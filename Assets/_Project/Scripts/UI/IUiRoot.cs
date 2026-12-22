using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    public interface IUiRoot
    {
        VisualElement Root { get; }

        // Set while a page lies over the whole tank.
        bool IsCovered { get; set; }
    }
}
