namespace SynapseWorld.Organisms.Worm
{
    public interface IMaleWormPose : IWormPose
    {
        // How far the pair of spicules is out, 0..1.
        float Spicules { get; }

        // Whether he has the fan and the rays of the adult; a larva's tail is a plain one.
        bool Mature { get; }
    }
}
