namespace SynapseWorld.UI.Presenters
{
    // Marks over the view that show where each animal is.
    public interface IMarkers
    {
        bool Shown { get; }

        void Toggle();
    }
}
