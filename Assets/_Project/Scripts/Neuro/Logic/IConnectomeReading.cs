using System;

namespace SynapseWorld.Neuro.Logic
{
    // A connectome's file that is read a part at a time, so that a browser goes on drawing meanwhile: the fly's has
    // fifteen million connections. A long file comes in several pieces, one after another.
    public interface IConnectomeReading
    {
        // How many pieces there are; zero until the head of the first is read.
        int Pieces { get; }

        // The one to go on with, counted from zero.
        int Piece { get; }

        // Reads on, about this many connections far. The connectome comes with the end of the last piece, and null before.
        IConnectome Advance(ReadOnlySpan<byte> piece, int connections);
    }
}
