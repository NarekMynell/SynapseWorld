namespace SynapseWorld.Organisms.Fly
{
    // A female as the male that courts her meets her.
    internal interface IFlyMate
    {
        // Whether her vaginal plates are open: she lets a male in.
        bool Open { get; }

        // A male mounts her. False if she is not open, is in the air or another is on her already.
        bool Take(IFlyBody male);

        // The male on her lets go, having given his sperm or not.
        void Release(bool inseminated);
    }
}
