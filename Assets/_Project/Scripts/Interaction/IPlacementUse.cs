namespace SynapseWorld.Interaction
{
    // Putting a new animal into the tank with the pointer.
    internal interface IPlacementUse
    {
        bool IsArmed { get; }

        // The animal was dragged in from the interface and the button is still down.
        bool IsDragging { get; }

        void Show(ScenePick pick, bool overInterface);

        void Drop(ScenePick pick, bool overInterface);

        void Cancel();
    }
}
