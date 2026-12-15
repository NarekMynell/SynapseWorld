using System.Collections.Generic;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.UI.Configs;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Right-hand panel. "Animal": what the selected animal is doing, what its senses report, the live activity of its
    // named neural populations, and optogenetic stimulation of each population. "Environment": the climate and stimuli.
    internal sealed class InspectorPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly UiConfig _config;
        private readonly ISelection _selection;
        private readonly IOrganismSpawner _spawner;
        private readonly ICameraRig _rig;
        private readonly INeuralView _neural;
        private readonly IEnvironmentPanel _environment;
        private readonly List<(SensorReading Reading, Label Value, VisualElement Fill)> _readingRows = new List<(SensorReading, Label, VisualElement)>();
        private readonly List<(NeuralChannel Channel, Label Value, TraceElement Trace)> _channelRows = new List<(NeuralChannel, Label, TraceElement)>();
        private readonly HashSet<(int Organism, string Channel)> _stimulated = new HashSet<(int, string)>();
        private VisualElement _animalPage, _environmentPage;
        private Button _animalTab, _environmentTab;
        private Label _behaviour, _speed;
        private IOrganism _shown;
        private float _refresh;

        public InspectorPresenter(IUiLayout layout, UiConfig config, ISelection selection, IOrganismSpawner spawner, ICameraRig rig, INeuralView neural,
            IEnvironmentPanel environment)
        {
            _layout = layout;
            _config = config;
            _selection = selection;
            _spawner = spawner;
            _rig = rig;
            _neural = neural;
            _environment = environment;
        }

        public void Start()
        {
            var panel = _layout.Inspector;
            var tabs = Widgets.Box("sw-tabs");
            _animalTab = Tab("Animal", () => Show(true));
            _environmentTab = Tab("Environment", () => Show(false));
            tabs.Add(_animalTab);
            tabs.Add(_environmentTab);
            panel.Add(tabs);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("sw-scroll");
            panel.Add(scroll);
            _animalPage = Widgets.Box();
            _environmentPage = Widgets.Box();
            scroll.Add(_animalPage);
            scroll.Add(_environmentPage);
            _environment.Build(_environmentPage);
            _selection.Changed += () => Show(true);
            Rebuild();
            Show(true);
        }

        public void Tick()
        {
            if (_shown != _selection.Selected) Rebuild();
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f || _shown == null) return;
            _refresh = 1f / _config.RefreshHz;
            _behaviour.text = _shown.Behaviour;
            _speed.text = $"{_shown.Speed:0.00} mm/s";
            if (_shown is ISensorReport report)
            {
                var readings = report.Readings;
                for (var i = 0; i < _readingRows.Count && i < readings.Count; i++)
                {
                    var r = readings[i];
                    _readingRows[i].Value.text = string.IsNullOrEmpty(r.Unit) ? $"{r.Value:0.00}" : $"{r.Value:0.##} {r.Unit}";
                    _readingRows[i].Fill.style.width = Length.Percent(Mathf.Clamp01(r.Normalised) * 100f);
                }
            }

            if (_shown is INeuralSubject subject)
            {
                foreach (var (channel, value, trace) in _channelRows)
                {
                    var spiking = subject.Network.DriveUnit == Neuro.Logic.DriveUnit.PoissonRateHz;
                    var sum = 0f;
                    foreach (var cell in channel.Cells) sum += spiking ? subject.Network.Output(cell) : Mathf.Max(0f, subject.Network.Activity(cell));
                    var mean = channel.Cells.Length > 0 ? sum / channel.Cells.Length : 0f;
                    trace.Push(mean);
                    value.text = spiking ? $"{mean:0.0} Hz" : $"{mean:0.000}";
                }
            }
        }

        private void Show(bool animal)
        {
            Widgets.SetOn(_animalTab, animal);
            Widgets.SetOn(_environmentTab, !animal);
            _animalPage.EnableInClassList("sw-hidden", !animal);
            _environmentPage.EnableInClassList("sw-hidden", animal);
        }

        private void Rebuild()
        {
            _shown = _selection.Selected;
            _animalPage.Clear();
            _readingRows.Clear();
            _channelRows.Clear();
            if (_shown == null)
            {
                _animalPage.Add(Widgets.Text("Select an animal to see its behaviour, its senses and the activity of its nervous system.", "sw-empty"));
                return;
            }

            var head = Widgets.Box("sw-section");
            var headline = Widgets.Text(_shown.Label, "sw-headline", "sw-medium");
            var species = Widgets.Text($"{_shown.Species.ScientificName} · {_shown.Species.Stage}", "sw-muted", "sw-italic-face");
            _behaviour = Widgets.Text(_shown.Behaviour, "sw-behaviour");
            _speed = Widgets.Text(string.Empty, "sw-mono");
            head.Add(headline);
            head.Add(species);
            var state = Widgets.Box("sw-row");
            state.Add(_behaviour);
            state.Add(_speed);
            head.Add(state);
            var actions = Widgets.Box("sw-actions");
            var organism = _shown;
            actions.Add(Widgets.Button(Glyph.Follow, "Pin", "Pin the camera to this animal (F). Esc lets it go.", () => _rig.Follow(organism)));
            actions.Add(Widgets.Button(Glyph.Neural, "Neurons", "Nervous-system view (N)", () => _neural.Toggle()));
            actions.Add(Widgets.Button(Glyph.Remove, "Remove", "Take this animal out of the habitat", () => _spawner.Despawn(organism)));
            head.Add(actions);
            _animalPage.Add(head);

            var readings = Widgets.Section(_animalPage, "Senses");
            if (_shown is ISensorReport report)
            {
                foreach (var reading in report.Readings)
                {
                    var row = Widgets.Box("sw-row");
                    row.Add(Widgets.Text(reading.Name ?? string.Empty, "sw-muted"));
                    var value = Widgets.Text(string.Empty, "sw-mono");
                    row.Add(value);
                    readings.Add(row);
                    readings.Add(Widgets.Meter(out var fill));
                    _readingRows.Add((reading, value, fill));
                }
            }

            var channels = Widgets.Section(_animalPage, "Neural activity", "optogenetics");
            if (_shown is INeuralSubject subject)
            {
                var samples = Mathf.RoundToInt(_config.TraceSeconds * _config.RefreshHz);
                foreach (var channel in subject.Channels)
                {
                    var block = Widgets.Box("sw-trace-row");
                    var row = Widgets.Box("sw-row");
                    var names = Widgets.Box();
                    names.Add(Widgets.Text(channel.Name, "sw-title"));
                    names.Add(Widgets.Text($"{channel.Description} · {channel.Cells.Length} cells", "sw-card-meta"));
                    row.Add(names);
                    var right = Widgets.Box("sw-row");
                    var value = Widgets.Text(string.Empty, "sw-mono");
                    right.Add(value);
                    var key = (organism.Id, channel.Name);
                    Button stimulate = null;
                    stimulate = Widgets.Button(null, "Stim", "Optogenetic activation of this population (light-gated channel, like CsChrimson)", () =>
                    {
                        var on = !_stimulated.Contains(key);
                        if (on) _stimulated.Add(key); else _stimulated.Remove(key);
                        foreach (var cell in channel.Cells) subject.Network.SetStimulus(cell, on ? 1f : 0f);
                        Widgets.SetOn(stimulate, on);
                    }, "sw-stim");
                    Widgets.SetOn(stimulate, _stimulated.Contains(key));
                    right.Add(stimulate);
                    row.Add(right);
                    block.Add(row);
                    var trace = new TraceElement(samples);
                    trace.AddToClassList(channel.Kind == NeuralChannelKind.Sensory ? "sw-sensory" : channel.Kind == NeuralChannelKind.Motor ? "sw-motor" : "sw-central");
                    block.Add(trace);
                    channels.Add(block);
                    _channelRows.Add((channel, value, trace));
                }
            }
        }

        private static Button Tab(string text, System.Action onClick)
        {
            var tab = new Button(onClick) { text = text };
            tab.ClearClassList();
            tab.AddToClassList("sw-tab");
            return tab;
        }
    }
}
