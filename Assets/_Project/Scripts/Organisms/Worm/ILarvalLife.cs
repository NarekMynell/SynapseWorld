namespace SynapseWorld.Organisms.Worm
{
    // A worm's way from the egg to its full length.
    internal interface ILarvalLife
    {
        // Whether the last moult is behind it.
        bool IsAdult { get; }

        // Whether it has its full length.
        bool IsGrown { get; }

        // The larval stage it is in, as a person would name it; empty for an adult.
        string Stage { get; }

        // Its life goes on by a short while, in hours at 20 C.
        void Grow(float hours);

        // Many hours pass at once; what is left of them after the last moult, below zero while it is still ahead.
        float Pass(float hours);
    }
}
