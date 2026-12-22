namespace SynapseWorld.Organisms.Worm
{
    // What a worm is built of besides its nervous system: its body, by the three things its owner does with it, the
    // motor between its neurons and its joints, the ground it lies on, and the flank its belly has come to lie on.
    internal readonly struct WormFlesh
    {
        public WormFlesh(IWormFrame frame, IWormPosture posture, IWormMotion motion, IWormMotor motor, IWormGround ground, IWormGrowth growth, float belly,
            float girdle, float larvalHours)
        {
            Frame = frame;
            Posture = posture;
            Motion = motion;
            Motor = motor;
            Ground = ground;
            Growth = growth;
            Belly = belly;
            Girdle = girdle;
            LarvalHours = larvalHours;
        }

        public IWormFrame Frame { get; }

        public IWormPosture Posture { get; }

        public IWormMotion Motion { get; }

        public IWormMotor Motor { get; }

        public IWormGround Ground { get; }

        public IWormGrowth Growth { get; }

        // +1 when the belly is to the left of the way to the tail, seen from above, -1 when to the right.
        public float Belly { get; }

        // Girth of this sex when adult, as a share of the adult hermaphrodite's.
        public float Girdle { get; }

        // Hours the animal has lived as a larva: none for a hatchling, WormLife.Grown for one set down full-grown.
        public float LarvalHours { get; }
    }
}
