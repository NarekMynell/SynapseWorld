namespace SynapseWorld.Organisms.Worm
{
    // Which way a worm goes, and how: what its command neurons and the first interneurons of its amphid senses make of it.
    internal interface IWormCommand
    {
        // Whether the command of forward crawling leads, or that of backward crawling.
        bool Forwards { get; }

        // How active the leading command is, 0..1.
        float Drive { get; }

        // How much of a deep turn of the head toward the belly is to follow a reversal, 0..1.
        float Turn { get; }

        // By what share of its bend a swing of the head is to end sooner than by itself; later where it is negative.
        float Steer { get; }

        // Reads the neurons as they are; what cells that only one sex has add to the backward command comes on top.
        void Decide(float dt, float extraReversal);
    }
}
