using System;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Configs;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // The tip of the thermal probe while it is held, glowing from blue to red with its temperature.
    internal sealed class InteractionOverlay : ILateTickable, IDisposable
    {
        private const float TipRadius = 0.9f;
        private static readonly int ColourId = Shader.PropertyToID("_Color");
        private static readonly int RimId = Shader.PropertyToID("_Rim");
        private static readonly Color Cold = new Color(0.3f, 0.6f, 1f, 0.75f);
        private static readonly Color Hot = new Color(1f, 0.35f, 0.1f, 0.8f);

        private readonly IStimulusReadout _stimuli;
        private readonly Material _material;
        private readonly Mesh _tip;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public InteractionOverlay(InteractionConfig config, IStimulusReadout stimuli)
        {
            _stimuli = stimuli;
            _material = new Material(config.OverlayShader) { name = "Overlay" };
            _tip = MeshKit.Ellipsoid(Vector3.one * TipRadius, 24, 16);
        }

        public void LateTick()
        {
            if (!_stimuli.HeatProbeActive) return;
            _block.SetColor(ColourId, Color.Lerp(Cold, Hot, Mathf.InverseLerp(5f, 45f, _stimuli.HeatProbeTemperature)));
            _block.SetFloat(RimId, 0.4f);
            var parameters = new RenderParams(_material) { matProps = _block, worldBounds = new Bounds(_stimuli.HeatProbePosition, Vector3.one * 10f) };
            Graphics.RenderMesh(parameters, _tip, 0, Matrix4x4.Translate(_stimuli.HeatProbePosition));
        }

        public void Dispose()
        {
            _material.SafeDestroy();
            _tip.SafeDestroy();
        }
    }
}
