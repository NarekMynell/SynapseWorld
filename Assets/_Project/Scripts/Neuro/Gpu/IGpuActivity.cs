using UnityEngine;

namespace SynapseWorld.Neuro.Gpu
{
    // Networks whose per-cell state lives on the GPU expose it for display without a readback.
    public interface IGpuActivity
    {
        GraphicsBuffer State { get; }

        int Offset { get; }
    }
}
