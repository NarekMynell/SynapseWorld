using System.Collections.Generic;
using SynapseWorld.UI.Elements;
using SynapseWorld.UI.Pages;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Four subjects, one open at a time. Choosing the open one again closes it.
    internal sealed class DockPresenter : IDockView, IStartable, ITickable
    {
        private const float RefreshSeconds = 0.15f;

        private readonly IUiLayout _layout;
        private readonly List<IDockPage> _pages;
        private readonly List<(Button Button, VisualElement Content)> _views = new List<(Button, VisualElement)>();
        private Label _title;
        private int _open = -1;
        private float _refresh;

        public DockPresenter(IUiLayout layout, IEnumerable<IDockPage> pages)
        {
            _layout = layout;
            _pages = new List<IDockPage>(pages);
            _pages.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        public bool IsOpen => _open >= 0;

        public void Close() => Show(-1);

        public void Start()
        {
            var head = Widgets.Box("sw-flyout-head");
            _title = Widgets.Text(string.Empty, "sw-headline");
            head.Add(_title);
            head.Add(Widgets.Button(Glyph.Remove, null, "Close", Close, "sw-flat"));
            _layout.Flyout.Add(head);
            var scroll = Widgets.Scroll();
            _layout.Flyout.Add(scroll);

            for (var i = 0; i < _pages.Count; i++)
            {
                var page = _pages[i];
                var index = i;
                var button = new Button(() => Show(_open == index ? -1 : index)) { text = string.Empty, tooltip = page.Tip };
                button.AddToClassList("sw-dock-button");
                button.Add(new GlyphElement(page.Glyph, true));
                button.Add(Widgets.Text(page.Name, "sw-dock-name"));
                _layout.Dock.Add(button);
                var content = Widgets.Box("sw-hidden");
                page.Build(content);
                scroll.Add(content);
                _views.Add((button, content));
            }
        }

        public void Tick()
        {
            if (_open < 0) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = RefreshSeconds;
            _pages[_open].Refresh();
        }

        private void Show(int index)
        {
            _open = index;
            _refresh = 0f;
            _layout.Flyout.EnableInClassList("sw-hidden", index < 0);
            for (var i = 0; i < _views.Count; i++)
            {
                Widgets.SetOn(_views[i].Button, i == index);
                _views[i].Content.EnableInClassList("sw-hidden", i != index);
            }

            if (index < 0) return;
            _title.text = _pages[index].Name;
            _pages[index].Refresh();
        }
    }
}
