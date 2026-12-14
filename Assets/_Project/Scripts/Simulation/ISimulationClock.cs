namespace SynapseWorld.Simulation
{
    public interface ISimulationClock
    {
        double Time { get; }

        float RequestedSpeed { get; }

        // Achieved simulated seconds per real second; below the request when the brains need more time than a frame has.
        float RealTimeFactor { get; }

        bool IsPaused { get; }

        // Simulated seconds advanced in the current frame.
        float FrameStep { get; }
    }
}
