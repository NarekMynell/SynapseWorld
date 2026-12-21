namespace SynapseWorld.Organisms.Worm
{
    // A worm as the step that moves all the worms together takes it through one moment: each braces itself against the
    // ground, then those that touch press on one another, then each moves.
    internal interface IWormMechanic : IWormBody
    {
        // Clears what pressed on the body and puts on it what the ground and the things on it press with.
        void Brace(float dt);

        // Puts on other bodies what this worm holds them with.
        void Couple(float dt);

        void Move(float dt);

        // Finds what is under the body, once a frame.
        void Ground(float seconds);

        // Lays the body down on it.
        void Settle(float seconds);
    }
}
