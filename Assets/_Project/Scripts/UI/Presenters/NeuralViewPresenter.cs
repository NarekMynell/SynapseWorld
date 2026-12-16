using System;
using System.Collections.Generic;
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
    // The nervous-system view: the tank dims and every animal's cell bodies and nerve fibres are drawn, each lit by its
    // own activity. The legend says which of the two are shown. In the natural view nothing of this is drawn.
    internal sealed class NeuralViewPresenter : INeuralView, IStartable, ITickable, IDisposable
    {
        private static readonly int XRayId = Shader.PropertyToID("_SW_XRay");

        private readonly IUiLayout _layout;
        private readonly IOrganismRegistry _registry;
        private readonly INervousSystemRenderer _renderer;
        private readonly List<INeuralDisplaySubject> _shown = new List<INeuralDisplaySubject>();
        private readonly List<INeuralDisplaySubject> _wanted = new List<INeuralDisplaySubject>();
        private readonly IPublisher<NoticeRaised> _notices;
        private VisualElement _legend;
        private Button _cells, _fibres;
        private float _fade;

        public NeuralViewPresenter(IUiLayout layout, IOrganismRegistry registry, INervousSystemRenderer renderer, IPublisher<NoticeRaised> notices)
        {
            _layout = layout;
            _registry = registry;
            _renderer = renderer;
            _notices = notices;
        }

        public bool IsOn { get; private set; }

        public void Start()
        {
            _legend = Widgets.Box("sw-legend", "sw-panel", "sw-hidden");
            _legend.Add(Widgets.Text("What is drawn", "sw-caps"));
            var layers = Widgets.Box("sw-segment", "sw-layers");
            _cells = Widgets.Button(null, "Cell bodies", "Draw every neuron as a dot at its position", () => _renderer.ShowCells = !_renderer.ShowCells);
            _fibres = Widgets.Button(null, "Nerve fibres", "Draw the neurites; where no fibre shapes are published, the synaptic connections", () => _renderer.ShowFibres = !_renderer.ShowFibres);
            layers.Add(_cells);
            layers.Add(_fibres);
            _legend.Add(layers);
            Row("Active cell or fibre", new Color(0.45f, 0.95f, 0.55f));
            Row("Sensory neuron", new Color(1f, 0.62f, 0.22f));
            Row("Interneuron", new Color(0.55f, 0.62f, 0.75f));
            Row("Motor neuron, muscle, effector", new Color(0.95f, 0.3f, 0.35f));
            Row("Optic lobe", new Color(0.35f, 0.55f, 1f));
            _legend.Add(Widgets.Text("At rest each cell and fibre keeps the colour of its type. Green light is activity, a calcium-indicator-like trace of the cell: it rises with each burst and fades over about a second.", "sw-hint"));
            _layout.Viewport.Insert(1, _legend);
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            if (IsOn && _registry.Organisms.Count == 0) _notices.Publish(new NoticeRaised("Put an animal in the tank to see its nervous system", false));
        }

        public void Tick()
        {
            _wanted.Clear();
            if (IsOn)
            {
                var organisms = _registry.Organisms;
                for (var i = 0; i < organisms.Count; i++) if (organisms[i] is INeuralSubject subject) _wanted.Add(subject.Display);
            }

            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                if (_wanted.Contains(_shown[i])) continue;
                _renderer.Hide(_shown[i]);
                _shown.RemoveAt(i);
            }

            foreach (var subject in _wanted)
            {
                if (_shown.Contains(subject)) continue;
                _renderer.Show(subject);
                _shown.Add(subject);
            }

            _fade = Mathf.MoveTowards(_fade, IsOn ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            Shader.SetGlobalFloat(XRayId, _fade);
            _legend.EnableInClassList("sw-hidden", !IsOn);
            Widgets.SetOn(_cells, _renderer.ShowCells);
            Widgets.SetOn(_fibres, _renderer.ShowFibres);
        }

        public void Dispose()
        {
            foreach (var subject in _shown) _renderer.Hide(subject);
            _shown.Clear();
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
