using System;

namespace SynapseWorld.Neuro.Logic
{
    internal sealed partial class ConnectomeFactory : IConnectomeFactory
    {
        public IConnectome Create(ReadOnlySpan<byte> file)
        {
            var reading = Begin();
            while (true)
            {
                var connectome = reading.Advance(file, int.MaxValue);
                if (connectome != null) return connectome;
            }
        }

        public IConnectomeReading Begin() => new Reading();
    }
}
