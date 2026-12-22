namespace SynapseWorld.Organisms.Worm
{
    // What a worm is built of besides its nervous system: its body, by the three things its owner does with it, the
    // command its neurons give and the motor between them and its joints, the ground it lies on, its life as a larva, and
    // the flank its belly has come to lie on.
    internal readonly struct WormFlesh
    {
        public WormFlesh(IWormFrame frame, IWormPosture posture, IWormMotion motion, IWormCommand command, IWormMotor motor, IWormGround ground, ILarvalLife youth,
            float belly)
        {
            Frame = frame;
            Posture = posture;
            Motion = motion;
            Command = command;
            Motor = motor;
            Ground = ground;
            Youth = youth;
            Belly = belly;
        }

        public IWormFrame Frame { get; }

        public IWormPosture Posture { get; }

        public IWormMotion Motion { get; }

        public IWormCommand Command { get; }

        public IWormMotor Motor { get; }

        public IWormGround Ground { get; }

        public ILarvalLife Youth { get; }

        // +1 when the belly is to the left of the way to the tail, seen from above, -1 when to the right.
        public float Belly { get; }
    }
}
