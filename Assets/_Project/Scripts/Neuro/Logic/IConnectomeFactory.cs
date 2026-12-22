namespace SynapseWorld.Neuro.Logic
{
    public interface IConnectomeFactory
    {
        // From all the pieces of its file.
        IConnectome Create(params byte[][] pieces);

        // The same a part at a time.
        IConnectomeReading Begin();
    }
}
