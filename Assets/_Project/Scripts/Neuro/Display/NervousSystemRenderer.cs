using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Configs;
using SynapseWorld.Neuro.Logic;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Neuro.Display
{
    // Draws the nervous systems being inspected: every cell as a disc and every neurite (or, without reconstructed
    // morphology, every synaptic connection of a small connectome) as a ribbon, lit by the live activity. Where the
    // cells and fibres lie is on the graphics card once for each connectome; an animal adds its activity and the bend
    // of its body.
    internal sealed partial class NervousSystemRenderer : INervousSystemRenderer, ILateTickable, IDisposable
    {
        // Half the width of a fibre, in cells.
        private const float FibreWidth = 0.3f;

        private readonly Material _cellsMaterial;
        private readonly Material _neuritesMaterial;
        private readonly Camera _camera;
        private readonly Plane[] _planes = new Plane[6];
        private readonly Dictionary<IConnectome, Atlas> _atlases = new Dictionary<IConnectome, Atlas>();
        private readonly Dictionary<INeuralDisplaySubject, Display> _displays = new Dictionary<INeuralDisplaySubject, Display>();
        private readonly List<INeuralDisplaySubject> _order = new List<INeuralDisplaySubject>();

        public NervousSystemRenderer(NeuroConfig config, Camera camera)
        {
            _camera = camera;
            _cellsMaterial = new Material(config.CellsShader) { name = "Neural cells" };
            _neuritesMaterial = new Material(config.NeuritesShader) { name = "Neurites" };
        }

        public bool ShowCells { get; set; } = true;

        public bool ShowFibres { get; set; } = true;

        public void Show(INeuralDisplaySubject subject)
        {
            if (_displays.ContainsKey(subject)) return;
            var connectome = subject.Readout.Connectome;
            if (!_atlases.TryGetValue(connectome, out var atlas)) _atlases[connectome] = atlas = new Atlas(connectome);
            atlas.Users++;
            _displays[subject] = new Display(subject, atlas);
            _order.Add(subject);
        }

        public void Hide(INeuralDisplaySubject subject)
        {
            if (!_displays.TryGetValue(subject, out var display)) return;
            _displays.Remove(subject);
            _order.Remove(subject);
            display.Dispose();
            var atlas = _atlases[display.Connectome];
            if (--atlas.Users > 0) return;
            _atlases.Remove(display.Connectome);
            atlas.Dispose();
        }

        public bool IsShown(INeuralDisplaySubject subject) => _displays.ContainsKey(subject);

        public void LateTick()
        {
            if (_order.Count == 0 || _camera == null) return;
            GeometryUtility.CalculateFrustumPlanes(_camera, _planes);
            var eye = _camera.transform.position;
            var pixelsAcross = _camera.pixelHeight / (2f * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            for (var i = 0; i < _order.Count; i++)
            {
                var bounds = _order[i].WorldBounds;
                if (!GeometryUtility.TestPlanesAABB(_planes, bounds)) continue;
                var pixels = bounds.size.magnitude * pixelsAcross / Mathf.Max(1e-3f, Mathf.Sqrt(bounds.SqrDistance(eye)));
                _displays[_order[i]].Draw(bounds, pixels, ShowCells ? _cellsMaterial : null, ShowFibres ? _neuritesMaterial : null);
            }
        }

        public void Dispose()
        {
            foreach (var display in _displays.Values) display.Dispose();
            foreach (var atlas in _atlases.Values) atlas.Dispose();
            _displays.Clear();
            _atlases.Clear();
            _order.Clear();
            UnityEngine.Object.Destroy(_cellsMaterial);
            UnityEngine.Object.Destroy(_neuritesMaterial);
        }
    }
}
