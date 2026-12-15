namespace SynapseWorld.Neuro.Logic
{
    public interface IConnectomeFactory
    {
        IConnectome Create(byte[] data);
    }
}
