namespace SynapseWorld.Organisms.Worm
{
    // An animal whose life can be taken some days on.
    internal interface IAged
    {
        // Whether a day let pass changes anything for it now.
        bool Ages { get; }

        void Age(float days);
    }
}
