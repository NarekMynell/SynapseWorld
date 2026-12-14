namespace SynapseWorld.Neuro.Logic
{
    // Light-gated channel activation, independent of sensory drive. Strength 0..1.
    public interface IOptogeneticInput
    {
        void SetStimulus(int cell, float strength);

        void ClearStimuli();
    }
}
