namespace SynapseWorld.UI.Presenters
{
    public interface INeuralView
    {
        bool IsOn { get; }

        void Toggle();
    }
}
