namespace SynapseWorld.Organisms.Worm
{
    // The body as it grows: longer and thicker, in the shape it has.
    internal interface IWormGrowth
    {
        // Length, mm, and girth as a share of the adult hermaphrodite's.
        void Resize(float length, float girdle);
    }
}
