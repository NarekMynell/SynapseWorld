using System;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using VContainer.Unity;

namespace SynapseWorld.App
{
    // In a development build only: writes down every pipeline the player makes, and saves the list when F9 is pressed.
    // In a browser that is a download. See "The start" in docs/architecture.md for when to do it anew.
    internal sealed class PipelineTrace : IInitializable, ITickable, IDisposable
    {
        private readonly GraphicsStateCollection _traced = new GraphicsStateCollection();

        public void Initialize() => _traced.BeginTrace();

        public void Tick()
        {
            if (Keyboard.current == null || !Keyboard.current.f9Key.wasPressedThisFrame) return;
            _traced.EndTrace();
            _traced.SaveToFile("Pipelines.graphicsstate");
            _traced.BeginTrace();
        }

        public void Dispose()
        {
            if (_traced.isTracing) _traced.EndTrace();
        }
    }
}
