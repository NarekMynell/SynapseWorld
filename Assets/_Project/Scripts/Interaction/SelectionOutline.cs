using System;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Interaction.Configs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Says which animal or thing is selected, and which one the pointer is on, by a line round it.
    internal sealed class SelectionOutline : IStartable, ILateTickable, IDisposable
    {
        private readonly ISelection _selection;
        private readonly ICameraRig _rig;
        private readonly Material _material;
        private readonly OutlinePass _pass;
        private bool _any;

        public SelectionOutline(InteractionConfig config, ISelection selection, ICameraRig rig)
        {
            _selection = selection;
            _rig = rig;
            _material = new Material(config.OutlineShader) { name = "Outline" };
            _pass = new OutlinePass(_material);
        }

        public void Start() => RenderPipelineManager.beginCameraRendering += Enqueue;

        public void LateTick()
        {
            _pass.Selected.Clear();
            _pass.Hovered.Clear();
            // The pinned animal is the picture; nothing needs to point it out.
            if (_selection.Selected != null && _selection.Selected != _rig.Followed) _selection.Selected.AppendShapes(_pass.Selected);
            _selection.SelectedThing?.AppendShapes(_pass.Selected);
            if (_selection.Hovered != null && _selection.Hovered != _selection.Selected && _selection.Hovered != _rig.Followed) _selection.Hovered.AppendShapes(_pass.Hovered);
            if (_selection.HoveredThing != null && _selection.HoveredThing != _selection.SelectedThing) _selection.HoveredThing.AppendShapes(_pass.Hovered);
            _any = _pass.Selected.Count + _pass.Hovered.Count > 0;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            _material.SafeDestroy();
        }

        private void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (!_any || camera != _rig.Camera) return;
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_pass);
        }
    }
}
