namespace SynapseWorld.Simulation
{
    public interface ISimulationStep
    {
        SimulationPhase Phase { get; }

        // Advances by simulated seconds; zero while paused, so views can still refresh.
        void Advance(float seconds);
    }
}
