namespace SynapseWorld.Simulation
{
    // Work that cannot keep up reports how far behind it is, so the clock slows simulated time instead of letting
    // parts of the world drift apart.
    public interface ISimulationLoad
    {
        // Requested simulated time divided by the time actually integrated last frame; 1 when keeping up.
        float Lag { get; }
    }
}
