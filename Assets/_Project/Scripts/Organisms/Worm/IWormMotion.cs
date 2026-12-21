namespace SynapseWorld.Organisms.Worm
{
    // The body as the step of the mechanics moves it and lays it down.
    internal interface IWormMotion
    {
        bool IsFalling { get; }

        void ClearLoads();

        // One step of the balance between drag, muscles and whatever presses on the body.
        void Step(float dt);

        // Lays the body on what is under it.
        void Settle(float dt);
    }
}
