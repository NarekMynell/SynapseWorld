namespace SynapseWorld.Organisms.Worm
{
    // What lies between a worm's nervous system and its joints: the stretch receptors of the motor neurons, and the
    // body-wall muscles.
    internal interface IWormMotor
    {
        // Whether the front of the body is held in a deep bend to one side.
        bool IsTurning { get; }

        // Reads the stretch receptors from the body as it is and writes their currents into the motor neurons.
        void Stretch(float dt, in MotorOrder order);

        // Reads the muscle cells and tells the joints what bend they ask for.
        void Contract(float dt, in MotorOrder order);
    }
}
