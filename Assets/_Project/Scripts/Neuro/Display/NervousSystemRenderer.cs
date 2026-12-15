using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Configs;
using SynapseWorld.Neuro.Gpu;
using SynapseWorld.Neuro.Logic;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Neuro.Display
{
    // Draws the nervous systems being inspected: every cell as a disc and every neurite (or, without reconstructed
    // morphology, every synaptic connection of a small connectome) as a ribbon, lit by the live activity.
    internal sealed class NervousSystemRenderer : INervousSystemRenderer, ILateTickable, IDisposable
    {
        private const int MaxWiringSegments = 6000;

        private static readonly int CellsId = Shader.PropertyToID("_Cells");
        private static readonly int ActivityId = Shader.PropertyToID("_Activity");
        private static readonly int SegmentsId = Shader.PropertyToID("_Segments");
        private static readonly int BodyToWorldId = Shader.PropertyToID("_BodyToWorld");
        private static readonly int OffsetId = Shader.PropertyToID("_ActivityOffset");
        private static readonly int ScaleId = Shader.PropertyToID("_ActivityScale");
        private static readonly int PointSizeId = Shader.PropertyToID("_PointSize");
        private static readonly int LineWidthId = Shader.PropertyToID("_LineWidth");

        private readonly Material _cellsMaterial;
        private readonly Material _neuritesMaterial;
        private readonly Dictionary<INeuralDisplaySubject, Display> _displays = new Dictionary<INeuralDisplaySubject, Display>();
        private readonly List<INeuralDisplaySubject> _order = new List<INeuralDisplaySubject>();

        public NervousSystemRenderer(NeuroConfig config)
        {
            _cellsMaterial = new Material(config.CellsShader) { name = "Neural cells" };
            _neuritesMaterial = new Material(config.NeuritesShader) { name = "Neurites" };
        }

        public bool ShowCells { get; set; } = true;

        public bool ShowFibres { get; set; } = true;

        public void Show(INeuralDisplaySubject subject)
        {
            if (_displays.ContainsKey(subject)) return;
            _displays[subject] = new Display(subject);
            _order.Add(subject);
        }

        public void Hide(INeuralDisplaySubject subject)
        {
            if (!_displays.TryGetValue(subject, out var display)) return;
            display.Dispose();
            _displays.Remove(subject);
            _order.Remove(subject);
        }

        public bool IsShown(INeuralDisplaySubject subject) => _displays.ContainsKey(subject);

        public void LateTick()
        {
            for (var i = 0; i < _order.Count; i++) _displays[_order[i]].Draw(_cellsMaterial, _neuritesMaterial, ShowCells, ShowFibres);
        }

        public void Dispose()
        {
            foreach (var display in _displays.Values) display.Dispose();
            _displays.Clear();
            _order.Clear();
            UnityEngine.Object.Destroy(_cellsMaterial);
            UnityEngine.Object.Destroy(_neuritesMaterial);
        }

        private sealed class Display : IDisposable
        {
            private readonly INeuralDisplaySubject _subject;
            private readonly IConnectome _connectome;
            private readonly GraphicsBuffer _cells;
            private readonly GraphicsBuffer _segments;
            private readonly GraphicsBuffer _activity;
            private readonly Vector4[] _cellData;
            private readonly Vector4[] _segmentData;
            private readonly Vector4[] _activityData;
            private readonly Vector3[] _bodyPoints;
            private readonly Vector3[] _worldPoints;
            private readonly int[] _segmentPoint;
            private readonly int _segmentCount;
            private readonly MaterialPropertyBlock _cellProperties = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock _segmentProperties = new MaterialPropertyBlock();
            private readonly float _scale;

            public Display(INeuralDisplaySubject subject)
            {
                _subject = subject;
                _connectome = subject.Readout.Connectome;
                var cells = _connectome.Cells;
                var n = _connectome.CellCount;
                _cellData = new Vector4[n];
                for (var i = 0; i < n; i++) _cellData[i] = new Vector4(cells.X[i], cells.Y[i], cells.Z[i], (float)cells.Classes[i]);

                var points = new List<Vector4>();
                var morphology = _connectome.Morphology;
                if (morphology != null)
                {
                    for (var c = 0; c < n; c++)
                    {
                        for (var p = morphology.PointStart[c]; p < morphology.PointStart[c + 1]; p++)
                        {
                            var parent = morphology.Parent[p];
                            if (parent < 0) continue;
                            points.Add(new Vector4(morphology.X[parent], morphology.Y[parent], morphology.Z[parent], c));
                            points.Add(new Vector4(morphology.X[p], morphology.Y[p], morphology.Z[p], c));
                        }
                    }
                }
                else if (_connectome.Chemical.EntryCount > MaxWiringSegments)
                {
                    // Too many connections to draw one by one, and no fibre shapes published: each cell gets one line
                    // to the partner it is most strongly wired to. That is a reading of the wiring, not a neurite.
                    var chemical = _connectome.Chemical;
                    for (var pre = 0; pre < n; pre++)
                    {
                        var best = -1;
                        var weight = 0;
                        for (var k = chemical.RowStart[pre]; k < chemical.RowStart[pre + 1]; k++)
                        {
                            if (Mathf.Abs(chemical.Weights[k]) <= weight) continue;
                            weight = Mathf.Abs(chemical.Weights[k]);
                            best = chemical.Targets[k];
                        }

                        if (best < 0) continue;
                        points.Add(new Vector4(cells.X[pre], cells.Y[pre], cells.Z[pre], pre));
                        points.Add(new Vector4(cells.X[best], cells.Y[best], cells.Z[best], pre));
                    }
                }
                else
                {
                    var chemical = _connectome.Chemical;
                    for (var pre = 0; pre < n; pre++)
                    {
                        for (var k = chemical.RowStart[pre]; k < chemical.RowStart[pre + 1]; k++)
                        {
                            var post = chemical.Targets[k];
                            points.Add(new Vector4(cells.X[pre], cells.Y[pre], cells.Z[pre], pre));
                            points.Add(new Vector4(cells.X[post], cells.Y[post], cells.Z[post], pre));
                        }
                    }
                }

                _segmentData = points.ToArray();
                _segmentCount = _segmentData.Length / 2;
                _cells = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, n), 16);
                _cells.SetData(_cellData);
                _segments = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(2, _segmentData.Length), 16);
                if (_segmentData.Length > 0) _segments.SetData(_segmentData);

                _bodyPoints = new Vector3[n + _segmentData.Length];
                _worldPoints = new Vector3[_bodyPoints.Length];
                _segmentPoint = new int[_segmentData.Length];
                for (var i = 0; i < n; i++) _bodyPoints[i] = _cellData[i];
                for (var i = 0; i < _segmentData.Length; i++) _bodyPoints[n + i] = _segmentData[i];

                if (!(subject.Readout is IGpuActivity))
                {
                    _activityData = new Vector4[n];
                    _activity = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, n), 16);
                }

                _scale = n > 20000 ? 1.4f : 2.2f;
                var size = n > 20000 ? 0.0016f : n > 1000 ? 0.0018f : 0.0045f;
                _cellProperties.SetFloat(PointSizeId, size);
                _segmentProperties.SetFloat(LineWidthId, size * 0.3f);
            }

            public void Draw(Material cellsMaterial, Material neuritesMaterial, bool showCells, bool showFibres)
            {
                var n = _connectome.CellCount;
                var matrix = _subject.BodyToWorld;
                if (_subject.MapToWorld(_bodyPoints, _worldPoints, _bodyPoints.Length))
                {
                    for (var i = 0; i < n; i++) _cellData[i] = new Vector4(_worldPoints[i].x, _worldPoints[i].y, _worldPoints[i].z, _cellData[i].w);
                    for (var i = 0; i < _segmentData.Length; i++)
                    {
                        var w = _worldPoints[n + i];
                        _segmentData[i] = new Vector4(w.x, w.y, w.z, _segmentData[i].w);
                    }

                    _cells.SetData(_cellData);
                    if (_segmentData.Length > 0) _segments.SetData(_segmentData);
                    matrix = Matrix4x4.identity;
                }

                GraphicsBuffer activity;
                var offset = 0;
                if (_subject.Readout is IGpuActivity gpu)
                {
                    activity = gpu.State;
                    offset = gpu.Offset;
                }
                else
                {
                    var readout = _subject.Readout;
                    for (var i = 0; i < n; i++) _activityData[i] = new Vector4(0f, 0f, readout.Activity(i), 0f);
                    _activity.SetData(_activityData);
                    activity = _activity;
                }

                foreach (var properties in new[] { _cellProperties, _segmentProperties })
                {
                    properties.SetBuffer(CellsId, _cells);
                    properties.SetBuffer(ActivityId, activity);
                    properties.SetBuffer(SegmentsId, _segments);
                    properties.SetMatrix(BodyToWorldId, matrix);
                    properties.SetInt(OffsetId, offset);
                    properties.SetFloat(ScaleId, _scale);
                }

                var bounds = _subject.WorldBounds;
                if (_segmentCount > 0 && showFibres)
                {
                    var segments = new RenderParams(neuritesMaterial) { matProps = _segmentProperties, worldBounds = bounds };
                    Graphics.RenderPrimitives(segments, MeshTopology.Triangles, _segmentCount * 6);
                }

                if (!showCells) return;
                var cells = new RenderParams(cellsMaterial) { matProps = _cellProperties, worldBounds = bounds };
                Graphics.RenderPrimitives(cells, MeshTopology.Triangles, n * 6);
            }

            public void Dispose()
            {
                _cells.Dispose();
                _segments.Dispose();
                _activity?.Dispose();
            }
        }
    }
}
