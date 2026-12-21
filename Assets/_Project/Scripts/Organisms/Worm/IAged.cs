namespace SynapseWorld.Organisms.Worm
{
    // An animal whose life can be taken some days on.
    internal interface IAged
    {
        float AdultDays { get; }

        void Age(float days);
    }
}
