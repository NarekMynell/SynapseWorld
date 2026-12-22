using System;
using SynapseWorld.Neuro.Gpu;
using SynapseWorld.Neuro.Logic;
using UnityEngine;

namespace SynapseWorld.Neuro.Display
{
    internal sealed partial class NervousSystemRenderer
    {
        private static readonly int CellsId = Shader.PropertyToID("_Cells");
        private static readonly int ActivityId = Shader.PropertyToID("_Activity");
        private static readonly int SegmentsId = Shader.PropertyToID("_Segments");
        private static readonly int AxisId = Shader.PropertyToID("_Axis");
        private static readonly int AxisFrameId = Shader.PropertyToID("_AxisFrame");
        private static readonly int BodyToWorldId = Shader.PropertyToID("_BodyToWorld");
        private static readonly int OffsetId = Shader.PropertyToID("_ActivityOffset");
        private static readonly int ScaleId = Shader.PropertyToID("_ActivityScale");
        private static readonly int PointSizeId = Shader.PropertyToID("_PointSize");
        private static readonly int LineWidthId = Shader.PropertyToID("_LineWidth");
        private static readonly int EveryId = Shader.PropertyToID("_Every");
        private static readonly int SwellingId = Shader.PropertyToID("_Swelling");
        private static readonly int RestLightId = Shader.PropertyToID("_RestLight");
        private static readonly int LightId = Shader.PropertyToID("_Light");

        // One animal's nervous system: the atlas of its connectome, lit by its activity and bent as its body is.
        private sealed class Display : IDisposable
        {
            private const int MostNodes = 64;
            // Of an animal that is small in the picture no more is drawn than it has pixels, and never less than this.
            private const int Least = 256;

            private readonly INeuralDisplaySubject _subject;
            private readonly INerveAtlas _atlas;
            private readonly GraphicsBuffer _activity;
            private readonly GraphicsBuffer _axis;
            private readonly Vector4[] _levels;
            private readonly Vector4[] _nodes = new Vector4[MostNodes];
            private readonly MaterialPropertyBlock _cells = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock _fibres = new MaterialPropertyBlock();

            public Display(INeuralDisplaySubject subject, INerveAtlas atlas)
            {
                _subject = subject;
                _atlas = atlas;
                Connectome = subject.Readout.Connectome;
                _axis = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MostNodes, 16);
                var activity = (subject.Readout as IGpuActivity)?.State;
                if (activity == null)
                {
                    _levels = new Vector4[Mathf.Max(1, atlas.CellCount)];
                    _activity = activity = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _levels.Length, 16);
                }

                Fill(_cells, activity, 1f);
                Fill(_fibres, activity, atlas.FibreLight);
            }

            public IConnectome Connectome { get; }

            public void Draw(Bounds bounds, float pixels, Material cells, Material fibres)
            {
                var readout = _subject.Readout;
                if (_levels != null)
                {
                    for (var i = 0; i < _atlas.CellCount; i++) _levels[i].z = readout.Activity(i);
                    _activity.SetData(_levels);
                }

                var nodes = _subject.Axis(_nodes);
                if (nodes > 0) _axis.SetData(_nodes, 0, 0, nodes);
                var frame = (Vector4)_subject.AxisFrame;
                frame.w = Mathf.Max(0, nodes - 1);
                var offset = readout is IGpuActivity gpu ? gpu.Offset : 0;
                Render(_fibres, fibres, _atlas.SegmentCount, bounds, pixels, frame, offset);
                Render(_cells, cells, _atlas.CellCount, bounds, pixels, frame, offset);
            }

            public void Dispose()
            {
                _activity?.Dispose();
                _axis.Dispose();
            }

            private void Fill(MaterialPropertyBlock look, GraphicsBuffer activity, float light)
            {
                look.SetBuffer(CellsId, _atlas.Cells);
                look.SetBuffer(SegmentsId, _atlas.Segments);
                look.SetBuffer(ActivityId, activity);
                look.SetBuffer(AxisId, _axis);
                look.SetFloat(ScaleId, _atlas.Brightness);
                look.SetFloat(PointSizeId, _atlas.PointSize);
                look.SetFloat(LineWidthId, _atlas.PointSize * FibreWidth);
                look.SetFloat(SwellingId, _atlas.Swelling);
                look.SetFloat(RestLightId, _atlas.RestLight);
                look.SetFloat(LightId, light);
            }

            private void Render(MaterialPropertyBlock look, Material material, int count, Bounds bounds, float pixels, Vector4 frame, int offset)
            {
                if (material == null || count == 0) return;
                // Halved until it fits, so that coming closer adds to what is there and changes none of it.
                var every = 1;
                var most = Mathf.Max(Least, pixels * pixels);
                while (count / every > most) every *= 2;
                look.SetMatrix(BodyToWorldId, _subject.BodyToWorld);
                look.SetVector(AxisFrameId, frame);
                look.SetInt(OffsetId, offset);
                look.SetInt(EveryId, every);
                var parameters = new RenderParams(material) { matProps = look, worldBounds = bounds };
                Graphics.RenderPrimitives(parameters, MeshTopology.Triangles, count / every * 6);
            }
        }
    }
}
