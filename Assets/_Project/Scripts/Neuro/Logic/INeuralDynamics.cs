namespace SynapseWorld.Neuro.Logic
{
    public interface INeuralDynamics
    {
        // Simulated seconds integrated so far.
        double Time { get; }

        void Advance(double seconds);
    }
}
