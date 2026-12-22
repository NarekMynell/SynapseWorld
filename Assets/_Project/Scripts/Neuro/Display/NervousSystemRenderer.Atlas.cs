using System;
using SynapseWorld.Neuro.Logic;
using Unity.Collections;
using UnityEngine;

namespace SynapseWorld.Neuro.Display
{
    internal sealed partial class NervousSystemRenderer
    {
        // Where the cells and fibres of one connectome lie, in the frame of its reconstruction.
        private sealed class Atlas : INerveAtlas, IDisposable
        {
            private const int MaxWiringSegments = 6000;

            public Atlas(IConnectome connectome)
            {
                var cells = connectome.Cells;
                CellCount = connectome.CellCount;
                PointSize = CellCount > 20000 ? 0.0016f : CellCount > 1000 ? 0.0018f : 0.0045f;
                Brightness = CellCount > 20000 ? 1.4f : 2.2f;
                // In a brain many cells deep a few active ones would hide all the others, and the resting ones each other.
                Swelling = CellCount > 20000 ? 0f : 1.5f;
                RestLight = CellCount > 20000 ? 0.3f : 0.7f;
                // Without published shapes the lines only say who is wired to whom, and stay behind the cells.
                FibreLight = connectome.Morphology != null ? 0.65f : 0.12f;
                using (var places = new NativeArray<Vector4>(Mathf.Max(1, CellCount), Allocator.Temp))
                {
                    var write = places;
                    for (var i = 0; i < CellCount; i++) write[i] = new Vector4(cells.X[i], cells.Y[i], cells.Z[i], (float)cells.Classes[i]);
                    Cells = new GraphicsBuffer(GraphicsBuffer.Target.Structured, places.Length, 16);
                    Cells.SetData(places);
                }

                using (var ends = Fibres(connectome))
                {
                    SegmentCount = ends.Length / 2;
                    Segments = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(2, ends.Length), 16);
                    if (ends.Length > 0) Segments.SetData(ends);
                }
            }

            public GraphicsBuffer Cells { get; }

            public GraphicsBuffer Segments { get; }

            public int CellCount { get; }

            public int SegmentCount { get; }

            public float PointSize { get; }

            public float Brightness { get; }

            public float Swelling { get; }

            public float RestLight { get; }

            public float FibreLight { get; }

            // Animals drawn from it.
            public int Users { get; set; }

            public void Dispose()
            {
                Cells.Dispose();
                Segments.Dispose();
            }

            // Two points for each stretch of a fibre, with the cell it belongs to.
            private static NativeArray<Vector4> Fibres(IConnectome connectome)
            {
                var cells = connectome.Cells;
                var chemical = connectome.Chemical;
                if (connectome.Morphology != null) return Neurites(connectome.Morphology, connectome.CellCount);

                Vector4 At(int place, int cell) => new Vector4(cells.X[place], cells.Y[place], cells.Z[place], cell);
                var k = 0;
                NativeArray<Vector4> ends;
                if (connectome is ISynapseHandover wiring && (chemical.EntryCount > MaxWiringSegments || chemical.EntryCount == 0))
                {
                    // Too many connections to draw one by one, or none left in main memory, and no fibre shapes
                    // published: each cell gets one line to the partner it is most strongly wired to. That is a reading
                    // of the wiring, not a neurite.
                    var strongest = wiring.StrongestPartner;
                    var paired = 0;
                    for (var pre = 0; pre < connectome.CellCount; pre++) if (strongest[pre] >= 0) paired++;
                    ends = new NativeArray<Vector4>(paired * 2, Allocator.Temp);
                    for (var pre = 0; pre < connectome.CellCount; pre++)
                    {
                        if (strongest[pre] < 0) continue;
                        ends[k++] = At(pre, pre);
                        ends[k++] = At(strongest[pre], pre);
                    }

                    return ends;
                }

                ends = new NativeArray<Vector4>(chemical.EntryCount * 2, Allocator.Temp);
                for (var pre = 0; pre < connectome.CellCount; pre++)
                {
                    for (var entry = chemical.RowStart[pre]; entry < chemical.RowStart[pre + 1]; entry++)
                    {
                        ends[k++] = At(pre, pre);
                        ends[k++] = At(chemical.Targets[entry], pre);
                    }
                }

                return ends;
            }

            private static NativeArray<Vector4> Neurites(CellMorphology shape, int cells)
            {
                var stretches = 0;
                for (var p = shape.PointStart[0]; p < shape.PointStart[cells]; p++) if (shape.Parent[p] >= 0) stretches++;
                var ends = new NativeArray<Vector4>(stretches * 2, Allocator.Temp);
                var k = 0;
                for (var cell = 0; cell < cells; cell++)
                {
                    for (var p = shape.PointStart[cell]; p < shape.PointStart[cell + 1]; p++)
                    {
                        var parent = shape.Parent[p];
                        if (parent < 0) continue;
                        ends[k++] = new Vector4(shape.X[parent], shape.Y[parent], shape.Z[parent], cell);
                        ends[k++] = new Vector4(shape.X[p], shape.Y[p], shape.Z[p], cell);
                    }
                }

                return ends;
            }
        }
    }
}
