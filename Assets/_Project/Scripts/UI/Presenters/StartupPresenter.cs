using System;
using MessagePipe;
using SynapseWorld.UI.Elements;
using SynapseWorld.UI.Messages;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class StartupPresenter : IStartable, IDisposable
    {
        private readonly IUiLayout _layout;
        private readonly ISubscriber<StartupProgressed> _progress;
        private VisualElement _overlay, _fill;
        private Label _stage;
        private IDisposable _subscription;
        private bool _done;

        public StartupPresenter(IUiLayout layout, ISubscriber<StartupProgressed> progress)
        {
            _layout = layout;
            _progress = progress;
        }

        public void Start()
        {
            _overlay = Widgets.Box("sw-loading");
            var panel = Widgets.Box("sw-loading-panel", "sw-panel");
            var brand = Widgets.Box("sw-brand");
            var logo = new GlyphElement(Glyph.Logo);
            logo.AddToClassList("sw-brand-mark");
            brand.Add(logo);
            brand.Add(Widgets.Text("SynapseWorld", "sw-brand-name", "sw-medium"));
            panel.Add(brand);
            panel.Add(Widgets.Text("Behaviour from wiring: four animals driven by their published connectomes.", "sw-hint"));
            var bar = Widgets.Box("sw-progress");
            _fill = Widgets.Box("sw-progress-fill");
            bar.Add(_fill);
            panel.Add(bar);
            _stage = Widgets.Text("Starting", "sw-mono");
            _stage.style.marginTop = 10;
            panel.Add(_stage);
            _overlay.Add(panel);
            _layout.Root.Add(_overlay);
            _subscription = _progress.Subscribe(OnProgress);
        }

        public void Dispose() => _subscription?.Dispose();

        private void OnProgress(StartupProgressed message)
        {
            // The rest of the animals come in while the panel is on its way out.
            if (_done) return;
            _fill.style.width = Length.Percent(Mathf.Clamp01(message.Progress) * 100f);
            _stage.text = message.Stage;
            if (message.Progress < 1f) return;
            _done = true;
            _overlay.style.opacity = 0f;
            _overlay.pickingMode = PickingMode.Ignore;
            _overlay.schedule.Execute(() => _overlay.RemoveFromHierarchy()).StartingIn(700);
        }
    }
}
