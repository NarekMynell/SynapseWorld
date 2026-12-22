using System;

namespace SynapseWorld.Neuro.Logic
{
    // A connectome's file that is read a part at a time, so that a browser goes on drawing meanwhile: the fly's has
    // fifteen million connections.
    public interface IConnectomeReading
    {
        // Reads on, about this many connections far. The file is the same at every call; the connectome comes with the
        // last of it, and null before.
        IConnectome Advance(ReadOnlySpan<byte> file, int connections);
    }
}
