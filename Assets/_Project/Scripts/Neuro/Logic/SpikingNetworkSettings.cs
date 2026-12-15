namespace SynapseWorld.Neuro.Logic
{
    // Leaky integrate-and-fire with exponential synaptic input, as in Shiu et al. (2024), plus optional
    // spike-frequency adaptation (CPU networks) and background synaptic noise. Units: mV, seconds, Hz.
    public sealed class SpikingNetworkSettings
    {
        public float TimeStep { get; set; } = 0.0005f;

        public float RestingPotential { get; set; } = -52f;

        public float ResetPotential { get; set; } = -52f;

        public float Threshold { get; set; } = -45f;

        public float MembraneTimeConstant { get; set; } = 0.020f;

        public float SynapticTimeConstant { get; set; } = 0.005f;

        public float RefractoryPeriod { get; set; } = 0.0022f;

        public float SynapticDelay { get; set; } = 0.0018f;

        // Jump in synaptic input per unit of connection weight.
        public float WeightPerUnit { get; set; } = 0.275f;

        // A sensory or optogenetic Poisson event: strong enough to make the receiving cell fire (Shiu et al.: 250 x 0.275 mV).
        public float PoissonEventWeight { get; set; } = 68.75f;

        public float StimulusRate { get; set; } = 150f;

        public float BackgroundRate { get; set; }

        public float BackgroundWeight { get; set; } = 2f;

        public float AdaptationTimeConstant { get; set; } = 0.2f;

        public float AdaptationIncrement { get; set; }

        public uint Seed { get; set; } = 1;
    }
}
