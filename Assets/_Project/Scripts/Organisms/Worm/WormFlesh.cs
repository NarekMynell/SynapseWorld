namespace SynapseWorld.Organisms.Worm
{
    // One body, by the three things its owner does with it.
    internal readonly struct WormFlesh
    {
        public WormFlesh(IWormFrame frame, IWormPosture posture, IWormMotion motion)
        {
            Frame = frame;
            Posture = posture;
            Motion = motion;
        }

        public IWormFrame Frame { get; }

        public IWormPosture Posture { get; }

        public IWormMotion Motion { get; }
    }
}
