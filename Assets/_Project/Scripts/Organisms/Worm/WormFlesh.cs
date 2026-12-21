namespace SynapseWorld.Organisms.Worm
{
    // What a worm is built of besides its nervous system: its body, by the three things its owner does with it, the
    // motor between its neurons and its joints, the ground it lies on, and the flank its belly has come to lie on.
    internal readonly struct WormFlesh
    {
        public WormFlesh(IWormFrame frame, IWormPosture posture, IWormMotion motion, IWormMotor motor, IWormGround ground, float belly)
        {
            Frame = frame;
            Posture = posture;
            Motion = motion;
            Motor = motor;
            Ground = ground;
            Belly = belly;
        }

        public IWormFrame Frame { get; }

        public IWormPosture Posture { get; }

        public IWormMotion Motion { get; }

        public IWormMotor Motor { get; }

        public IWormGround Ground { get; }

        // +1 when the belly is to the left of the way to the tail, seen from above, -1 when to the right.
        public float Belly { get; }
    }
}
