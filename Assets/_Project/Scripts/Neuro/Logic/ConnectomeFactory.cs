namespace SynapseWorld.Neuro.Logic
{
    internal sealed partial class ConnectomeFactory : IConnectomeFactory
    {
        public IConnectome Create(params byte[][] pieces)
        {
            var reading = Begin();
            while (true)
            {
                if (reading.Pieces > pieces.Length) throw new ConnectomeFormatException($"{pieces.Length} pieces of {reading.Pieces} are here.");
                var connectome = reading.Advance(pieces[reading.Piece], int.MaxValue);
                if (connectome != null) return connectome;
            }
        }

        public IConnectomeReading Begin() => new Reading();
    }
}
