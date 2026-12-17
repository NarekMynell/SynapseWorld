namespace SynapseWorld.Organisms.Worm
{
    // A hermaphrodite as a male meets her: a body with the vulva at the middle of it.
    internal interface IMate : IWormBody
    {
        bool IsMated { get; }

        void Inseminate();
    }
}
