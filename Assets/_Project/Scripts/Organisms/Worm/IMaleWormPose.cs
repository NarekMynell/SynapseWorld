namespace SynapseWorld.Organisms.Worm
{
    public interface IMaleWormPose : IWormPose
    {
        // How far the pair of spicules is out, 0..1.
        float Spicules { get; }
    }
}
