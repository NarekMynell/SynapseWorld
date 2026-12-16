using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal sealed class ToolUse : IToolUse, IRemoval
    {
        private const float ProbeGap = 1.5f;
        private const float BeamLength = 120f;

        private readonly IToolbox _tools;
        private readonly ISelection _selection;
        private readonly IOrganismSpawner _spawner;
        private readonly IHabitatItems _items;
        private readonly IStimulusControl _stimuli;
        private readonly IPublisher<NoticeRaised> _notices;

        public ToolUse(IToolbox tools, ISelection selection, IOrganismSpawner spawner, IHabitatItems items, IStimulusControl stimuli, IPublisher<NoticeRaised> notices)
        {
            _tools = tools;
            _selection = selection;
            _spawner = spawner;
            _items = items;
            _stimuli = stimuli;
            _notices = notices;
        }

        public bool IsPointer => _tools.Active == ToolKind.Select;

        public bool IsHeldTool => _tools.Active == ToolKind.Heat || _tools.Active == ToolKind.Light;

        public void Click(ScenePick pick)
        {
            switch (_tools.Active)
            {
                case ToolKind.Touch:
                    if (pick.Animal is ITouchable animal) animal.Touch(pick.OnAnimal, _tools.TouchForce);
                    else if (pick.HasSurface) _stimuli.Tap(pick.Surface, _tools.TouchForce * 0.4f);
                    break;
                case ToolKind.Pipette:
                    if (_tools.Substance == null || !pick.HasSurface) break;
                    _items.Place(_tools.Substance, pick.Surface, pick.Normal);
                    break;
                case ToolKind.Tap:
                    if (pick.HasSurface) _stimuli.Tap(pick.Surface, 1f);
                    break;
                case ToolKind.Air:
                    if (pick.HasSurface) _stimuli.AirPuff(pick.Surface - pick.Ray.direction * 40f, pick.Ray.direction, 600f);
                    break;
            }
        }

        public void Hold(ScenePick pick)
        {
            if (!pick.HasSurface) return;
            if (_tools.Active == ToolKind.Heat)
            {
                _stimuli.SetHeatProbe(true, pick.Surface + pick.Normal * ProbeGap, _tools.ProbeTemperature);
                return;
            }

            var origin = pick.Surface + new Vector3(-0.2f, 1f, 0.15f).normalized * BeamLength;
            _stimuli.SetLightBeam(true, origin, (pick.Surface - origin).normalized, _tools.BeamIrradiance);
        }

        public void Stop()
        {
            _stimuli.SetHeatProbe(false, Vector3.zero, 0f);
            _stimuli.SetLightBeam(false, Vector3.zero, Vector3.down, 0f);
        }

        public void PutDown() => _tools.Use(ToolKind.Select);

        public void RemoveSelected()
        {
            if (_selection.Selected != null) Remove(_selection.Selected);
            else if (_selection.SelectedThing != null) Remove(_selection.SelectedThing);
        }

        public bool CanRemove(IHabitatProp thing) => thing is IHabitatItem;

        public void Remove(IOrganism organism)
        {
            var label = organism.Label;
            _spawner.Despawn(organism);
            _notices.Publish(new NoticeRaised($"{label} removed", false));
        }

        public void Remove(IHabitatProp thing)
        {
            if (!(thing is IHabitatItem item)) return;
            if (_selection.SelectedThing == thing) _selection.Clear();
            _selection.Hover(null, null);
            _items.Remove(item);
            _notices.Publish(new NoticeRaised($"{thing.Label} removed", false));
        }
    }
}
