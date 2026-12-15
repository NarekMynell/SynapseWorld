using UnityEngine;

namespace SynapseWorld.Neuro.Gpu
{
    internal interface IGpuBrainHost
    {
        double Time { get; }

        int Cells { get; }

        GraphicsBuffer State { get; }

        int DriveSlot(int cell);

        int EnsureDriveSlot(int cell);

        int EnsureMonitorSlot(int cell);

        void SetRate(int animal, int slot, float hertz);

        void SetBackgroundLevel(int animal, float level);
    }
}
