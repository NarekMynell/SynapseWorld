using System;
using MessagePipe;
using SynapseWorld.Interaction;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Neuro.Display;
using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The nervous-system view: the world dims, the selected animal's cells and neurites light up with activity.
    internal sealed class NeuralViewPresenter : INeuralView, IStartable, ITickable, IDisposable
    {
        private static readonly int XRayId = Shader.PropertyToID("_SW_XRay");

        private readonly IUiLayout _layout;
        private readonly ISelection _selection;
        private readonly INervousSystemRenderer _renderer;
        private readonly IPublisher<NoticeRaised> _notices;
        private INeuralDisplaySubject _shown;
        private VisualElement _legend;
        private float _fade;

        public NeuralViewPresenter(IUiLayout layout, ISelection selection, INervousSystemRenderer renderer, IPublisher<NoticeRaised> notices)
        {
            _layout = layout;
            _selection = selection;
            _renderer = renderer;
            _notices = notices;
        }

        public bool IsOn { get; private set; }

        public void Start()
        {
            _legend = Widgets.Box("sw-legend", "sw-panel", "sw-hidden");
            _legend.Add(Widgets.Text("NERVOUS SYSTEM", "sw-caps"));
            Row("Active cell", new Color(0.45f, 0.95f, 0.55f));
            Row("Sensory neuron", new Color(1f, 0.62f, 0.22f));
            Row("Interneuron", new Color(0.55f, 0.62f, 0.75f));
            Row("Motor neuron, muscle, effector", new Color(0.95f, 0.3f, 0.35f));
            Row("Optic lobe", new Color(0.35f, 0.55f, 1f));
            _legend.Add(Widgets.Text("Brightness follows a calcium-indicator-like trace of each cell's activity.", "sw-hint"));
            _layout.Overlay.Add(_legend);
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            if (IsOn && _selection.Selected == null) _notices.Publish(new NoticeRaised("Select an animal to see its nervous system", false));
        }

        public void Tick()
        {
            var subject = IsOn ? (_selection.Selected as INeuralSubject)?.Display : null;
            if (subject != _shown)
            {
                if (_shown != null) _renderer.Hide(_shown);
                if (subject != null) _renderer.Show(subject);
                _shown = subject;
            }

            _fade = Mathf.MoveTowards(_fade, _shown != null ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            Shader.SetGlobalFloat(XRayId, _fade);
            _legend.EnableInClassList("sw-hidden", _shown == null);
        }

        public void Dispose()
        {
            if (_shown != null) _renderer.Hide(_shown);
            Shader.SetGlobalFloat(XRayId, 0f);
        }

        private void Row(string text, Color colour)
        {
            var row = Widgets.Box("sw-row");
            row.style.justifyContent = Justify.FlexStart;
            var swatch = Widgets.Box("sw-swatch");
            swatch.style.backgroundColor = colour;
            row.Add(swatch);
            row.Add(Widgets.Text(text, "sw-muted"));
            _legend.Add(row);
        }
    }
}
