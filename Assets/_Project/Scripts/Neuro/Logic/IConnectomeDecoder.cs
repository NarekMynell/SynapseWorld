namespace SynapseWorld.Neuro.Logic
{
    public interface IConnectomeDecoder
    {
        Connectome Decode(byte[] data);
    }
}
