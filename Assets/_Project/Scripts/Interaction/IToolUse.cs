namespace SynapseWorld.Interaction
{
    // What the tool in hand does in the tank.
    internal interface IToolUse
    {
        // The bare pointer: picks and carries.
        bool IsPointer { get; }

        // Works for as long as the button is down (the thermal probe, the light beam).
        bool IsHeldTool { get; }

        void Click(ScenePick pick);

        void Hold(ScenePick pick);

        void Stop();

        // Back to the bare pointer.
        void PutDown();

        // Takes the selected animal or substance out of the tank.
        void RemoveSelected();
    }
}
