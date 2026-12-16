using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Pages
{
    // One subject of the dock: a button, and the page it opens.
    internal interface IDockPage
    {
        // Position in the dock, from the top.
        int Order { get; }

        string Name { get; }

        Glyph Glyph { get; }

        string Tip { get; }

        // Fills the page once, when the interface is built.
        void Build(VisualElement page);

        // Called a few times a second while the page is open.
        void Refresh();
    }
}
