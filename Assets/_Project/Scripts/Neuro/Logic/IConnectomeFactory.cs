using System;

namespace SynapseWorld.Neuro.Logic
{
    public interface IConnectomeFactory
    {
        IConnectome Create(ReadOnlySpan<byte> file);

        // The same a part at a time.
        IConnectomeReading Begin();
    }
}
