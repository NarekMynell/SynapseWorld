namespace SynapseWorld.Neuro.Logic
{
    // Graded-potential network of Kunert, Shlizerman & Kutz (2014) and Kim, Kunert & Shlizerman (2019).
    // Units: pF, pS, mV, seconds.
    public sealed class GradedNetworkSettings
    {
        public float TimeStep { get; set; } = 0.001f;

        public float Capacitance { get; set; } = 1.5f;

        public float LeakConductance { get; set; } = 10f;

        public float LeakReversal { get; set; } = -35f;

        public float GapConductancePerJunction { get; set; } = 100f;

        public float SynapticConductancePerSynapse { get; set; } = 100f;

        public float ExcitatoryReversal { get; set; } = 0f;

        public float InhibitoryReversal { get; set; } = -48f;

        public float ActivationRate { get; set; } = 1f;

        public float DeactivationRate { get; set; } = 5f;

        public float SigmoidSlope { get; set; } = 0.125f;

        // Channel and synaptic noise: Ornstein-Uhlenbeck current with this standard deviation, pA.
        public float NoiseCurrent { get; set; }

        public float NoiseTimeConstant { get; set; } = 0.1f;

        public uint Seed { get; set; } = 1;

        // Optogenetic photocurrent at full strength, pA.
        public float StimulusCurrent { get; set; } = 30f;
    }
}
