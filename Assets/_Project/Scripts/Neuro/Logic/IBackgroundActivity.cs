namespace SynapseWorld.Neuro.Logic
{
    // Background synaptic activity of the whole nervous system. Arousal, hunger and other neuromodulatory states are
    // not in a wiring diagram; a body that models one expresses it here, as how strongly every cell is bombarded.
    public interface IBackgroundActivity
    {
        // 1 is the level the network was created with; 0 is none.
        void SetBackgroundLevel(float level);
    }
}
