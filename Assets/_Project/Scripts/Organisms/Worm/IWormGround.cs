namespace SynapseWorld.Organisms.Worm
{
    // The ground under a worm and what stands on it.
    internal interface IWormGround
    {
        // How much of the body is under water, 0..1.
        float Submerged { get; }

        // Puts on the body what the tank, banks, stones and stems in its way press with; an end that runs into them
        // feels it.
        void Brace(IWormBody feeler);

        // Finds what the body lies on, looking afresh ten times a second, and where its leading end meets a bank.
        void Survey(float seconds, bool forwards);
    }
}
