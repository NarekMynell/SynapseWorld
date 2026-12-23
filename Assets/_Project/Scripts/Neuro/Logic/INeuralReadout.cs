namespace SynapseWorld.Neuro.Logic
{
    public interface INeuralReadout
    {
        IConnectome Connectome { get; }

        // Calcium-indicator-like signal: 0 at rest, toward 1 when strongly active, negative when hyperpolarised.
        float Activity(int cell);

        // Spiking models: smoothed firing rate in Hz. Graded models: synaptic release level 0..1.
        float Output(int cell);

        // Asks for the output of these cells from now on. A network that cannot count every cell's spikes counts those it
        // is asked for, and until then gives a cell's own drive as its output.
        void Watch(int[] cells);
    }
}
