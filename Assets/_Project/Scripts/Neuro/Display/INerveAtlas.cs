using UnityEngine;

namespace SynapseWorld.Neuro.Display
{
    // Where the cells and fibres of one connectome lie, on the graphics card for every animal that has it.
    internal interface INerveAtlas
    {
        GraphicsBuffer Cells { get; }

        GraphicsBuffer Segments { get; }

        int CellCount { get; }

        int SegmentCount { get; }

        float PointSize { get; }

        float Brightness { get; }

        // How much an active cell grows, as a share of its size.
        float Swelling { get; }

        // Light of a cell at rest, as a share of an active one's, and of a fibre, as a share of a cell's.
        float RestLight { get; }

        float FibreLight { get; }
    }
}
