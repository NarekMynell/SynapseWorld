namespace SynapseWorld.Simulation
{
    // How much simulated time a frame has room for.
    internal interface ISimulationPace
    {
        // The seconds of simulated time to take now, of those that were asked for.
        float Take(float wanted);

        // What the step just taken came to: the milliseconds of the work that grows with simulated time, and how far
        // behind the work done elsewhere has fallen.
        void Account(float step, float milliseconds, float lag);
    }
}
