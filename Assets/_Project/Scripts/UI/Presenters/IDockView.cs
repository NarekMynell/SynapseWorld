namespace SynapseWorld.UI.Presenters
{
    public interface IDockView
    {
        bool IsOpen { get; }

        void Close();
    }
}
