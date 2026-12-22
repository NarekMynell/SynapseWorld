using System.Collections.Generic;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.UI.Configs;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // About the selected animal: what it is doing, what its sense organs report, and the live activity of its named
    // groups of neurons, each of which can be switched on with light. There is no panel while no animal is selected.
    internal sealed class InspectorPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly UiConfig _config;
        private readonly ISelection _selection;
        private readonly IRemoval _removal;
        private readonly IPairing _pairing;
        private readonly IAgeing _ageing;
        private readonly ICameraRig _rig;
        private readonly INeuralView _neural;
        private readonly List<(Label Value, VisualElement Fill)> _readings = new List<(Label, VisualElement)>();
        private readonly List<(NeuralChannel Channel, Label Value, TraceElement Trace)> _channels = new List<(NeuralChannel, Label, TraceElement)>();
        private readonly HashSet<(int Organism, string Channel)> _stimulated = new HashSet<(int, string)>();
        private VisualElement _page;
        private Label _behaviour, _speed, _stage, _condition;
        private Button _follow;
        private SpeciesDefinition _mate;
        private bool _ages;
        private IOrganism _shown;
        private IOrganism _closed;
        private float _refresh;
        private bool _named;

        public InspectorPresenter(IUiLayout layout, UiConfig config, ISelection selection, IRemoval removal, IPairing pairing, ICameraRig rig,
            INeuralView neural, IAgeing ageing)
        {
            _layout = layout;
            _config = config;
            _selection = selection;
            _removal = removal;
            _pairing = pairing;
            _ageing = ageing;
            _rig = rig;
            _neural = neural;
        }

        public void Start()
        {
            var scroll = Widgets.Scroll();
            _layout.Inspector.Add(scroll);
            _page = Widgets.Box();
            scroll.Add(_page);
        }

        public void Tick()
        {
            var wanted = _selection.Selected;
            if (wanted != _closed) _closed = null;
            if (wanted != null && wanted == _closed) wanted = null;
            if (_shown != wanted || !IsCurrent(wanted)) Build(wanted);
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f || _shown == null) return;
            _refresh = 1f / _config.RefreshHz;
            _behaviour.text = _shown.Behaviour;
            _stage.text = _shown.Stage;
            _condition.text = _shown.Condition;
            _speed.text = $"{_shown.Speed:0.00} mm/s";
            Widgets.SetOn(_follow, _rig.Followed == _shown);
            ShowReadings();
            ShowChannels();
        }

        // What can be done for an animal changes when a larva comes of age.
        private bool IsCurrent(IOrganism animal) =>
            animal == null || IsNamed(animal) && _pairing.MateFor(animal) == _mate && _ageing.Ages(animal) == _ages;

        // An animal names its readings when it first senses something; until then there is nothing to show.
        private bool IsNamed(IOrganism animal)
        {
            if (!(animal is ISensorReport report) || report.Readings.Count == 0) return true;
            var named = !string.IsNullOrEmpty(report.Readings[0].Name);
            return named == _named && (!named || report.Readings.Count == _readings.Count);
        }

        private void ShowReadings()
        {
            if (!(_shown is ISensorReport report)) return;
            var readings = report.Readings;
            for (var i = 0; i < _readings.Count && i < readings.Count; i++)
            {
                var r = readings[i];
                _readings[i].Value.text = string.IsNullOrEmpty(r.Unit) ? $"{r.Value:0.00}" : $"{r.Value:0.##} {r.Unit}";
                _readings[i].Fill.style.width = Length.Percent(Mathf.Clamp01(r.Normalised) * 100f);
            }
        }

        private void ShowChannels()
        {
            if (!(_shown is INeuralSubject subject)) return;
            var spiking = subject.Network.DriveUnit == Neuro.Logic.DriveUnit.PoissonRateHz;
            foreach (var (channel, value, trace) in _channels)
            {
                var sum = 0f;
                foreach (var cell in channel.Cells) sum += spiking ? subject.Network.Output(cell) : Mathf.Max(0f, subject.Network.Activity(cell));
                var mean = channel.Cells.Length > 0 ? sum / channel.Cells.Length : 0f;
                trace.Push(mean);
                value.text = spiking ? $"{mean:0.0} Hz" : $"{mean * 100f:0} %";
            }
        }

        private void Build(IOrganism animal)
        {
            _shown = animal;
            _refresh = 0f;
            _page.Clear();
            _readings.Clear();
            _channels.Clear();
            _layout.Inspector.EnableInClassList("sw-hidden", animal == null);
            if (animal == null) return;
            Head(animal);

            if (animal is ISensorReport report)
            {
                var section = Widgets.Section(_page, "What it senses");
                _named = report.Readings.Count > 0 && !string.IsNullOrEmpty(report.Readings[0].Name);
                if (!_named) section.Add(Widgets.Text("Senses once the simulation runs", "sw-muted"));
                for (var i = 0; _named && i < report.Readings.Count; i++)
                {
                    var row = Widgets.Box("sw-reading");
                    var head = Widgets.Box("sw-row");
                    head.Add(Widgets.Text(report.Readings[i].Name ?? string.Empty, "sw-muted"));
                    var value = Widgets.Text(string.Empty, "sw-mono");
                    head.Add(value);
                    row.Add(head);
                    row.Add(Widgets.Meter(out var fill));
                    section.Add(row);
                    _readings.Add((value, fill));
                }
            }

            if (animal is INeuralSubject subject)
            {
                var section = Widgets.Section(_page, "What its neurons do");
                section.Add(Widgets.Text("Excite switches a group of cells on with light, as optogenetics does.", "sw-hint", "sw-hint-top"));
                foreach (var channel in subject.Channels) section.Add(Channel(animal, subject, channel));
            }
        }

        private void Head(IOrganism animal)
        {
            var head = Widgets.Box("sw-section");
            var top = Widgets.Box("sw-flyout-head", "sw-inspector-head");
            var names = Widgets.Box();
            names.Add(Widgets.Text(animal.Label, "sw-headline"));
            names.Add(Widgets.Text(animal.Species.ScientificName, "sw-latin"));
            _stage = Widgets.Text(animal.Stage, "sw-small");
            names.Add(_stage);
            _condition = Widgets.Text(animal.Condition, "sw-small", "sw-wrap");
            _condition.EnableInClassList("sw-hidden", string.IsNullOrEmpty(animal.Condition));
            names.Add(_condition);
            top.Add(names);
            top.Add(Widgets.Button(Glyph.Remove, null, "Close", () => _closed = animal, "sw-flat"));
            head.Add(top);
            var state = Widgets.Box("sw-row");
            _behaviour = Widgets.Text(animal.Behaviour, "sw-behaviour");
            _speed = Widgets.Text(string.Empty, "sw-mono");
            state.Add(_behaviour);
            state.Add(_speed);
            head.Add(state);
            var actions = Widgets.Box("sw-actions");
            _follow = Widgets.Button(Glyph.Follow, "Follow", "Keep the view on this animal (F)", () =>
            {
                if (_rig.Followed == animal) _rig.StopFollowing();
                else _rig.Follow(animal);
            });
            actions.Add(_follow);
            actions.Add(Widgets.Button(Glyph.Neural, "Nerves", "Show or hide the nervous systems (N)", _neural.Toggle));
            actions.Add(Widgets.Button(Glyph.Remove, "Remove", "Take this animal out of the tank (Delete)", () => _removal.Remove(animal)));
            head.Add(actions);
            _mate = _pairing.MateFor(animal);
            _ages = _ageing.Ages(animal);
            if (_mate != null || _ages)
            {
                var company = Widgets.Box("sw-actions");
                if (_mate != null) company.Add(Widgets.Button(Glyph.Mate, "Add a mate", $"Put an {_mate.Stage} beside this one and watch them", () => _pairing.BringMate(animal)));
                if (_ages) company.Add(Widgets.Button(Glyph.Day, "A day later", "Let a day pass for it: a larva grows where it feeds; a hermaphrodite uses her sperm and lays the eggs of that day, and those she laid before grow a day older", () => _ageing.LetDayPass(animal)));
                head.Add(company);
            }

            _page.Add(head);
        }

        private VisualElement Channel(IOrganism animal, INeuralSubject subject, NeuralChannel channel)
        {
            var block = Widgets.Box("sw-trace-row");
            var row = Widgets.Box("sw-row");
            var names = Widgets.Box("sw-row-text");
            names.Add(Widgets.Text(channel.Name, "sw-title"));
            names.Add(Widgets.Text($"{channel.Description}, {channel.Cells.Length} {(channel.Cells.Length == 1 ? "cell" : "cells")}", "sw-small", "sw-wrap"));
            row.Add(names);
            var value = Widgets.Text(string.Empty, "sw-mono");
            row.Add(value);
            var key = (animal.Id, channel.Name);
            Button excite = null;
            excite = Widgets.Button(null, "Excite", "Switch this group of cells on or off with light", () =>
            {
                var on = !_stimulated.Contains(key);
                if (on) _stimulated.Add(key);
                else _stimulated.Remove(key);
                foreach (var cell in channel.Cells) subject.Network.SetStimulus(cell, on ? 1f : 0f);
                Widgets.SetOn(excite, on);
            }, "sw-stim");
            Widgets.SetOn(excite, _stimulated.Contains(key));
            row.Add(excite);
            block.Add(row);
            var trace = new TraceElement(Mathf.RoundToInt(_config.TraceSeconds * _config.RefreshHz));
            trace.AddToClassList(channel.Kind == NeuralChannelKind.Sensory ? "sw-sensory" : channel.Kind == NeuralChannelKind.Motor ? "sw-motor" : "sw-central");
            block.Add(trace);
            _channels.Add((channel, value, trace));
            return block;
        }
    }
}
