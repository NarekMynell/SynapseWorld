namespace SynapseWorld.Organisms.Worm
{
    // What the command neurons and the state of the animal make of the motor circuit at this moment.
    internal readonly struct MotorOrder
    {
        public MotorOrder(bool forwards, float vigour, float tempo, float hold, float turn, float steer)
        {
            Turn = turn;
            Steer = steer;
            Forwards = forwards;
            Vigour = vigour;
            Tempo = tempo;
            Hold = hold;
        }

        // Which command leads: the wave runs from the head, or from the tail.
        public bool Forwards { get; }

        // How strongly the leading command lets its motor neurons answer, 0 to a little over 1.
        public float Vigour { get; }

        // Muscle tempo against that at 20 C.
        public float Tempo { get; }

        // Steady current in the forward motor neurons while the wave runs forward, pA.
        public float Hold { get; }

        // How much of a deep turn of the head toward the belly follows when backing ends, 0..1.
        public float Turn { get; }

        // By what share of its bend a swing of the head ends sooner than by itself; later where it is negative.
        public float Steer { get; }
    }
}
