namespace SynapseWorld.Neuro.Logic
{
    // Sensory transduction writes here. Spiking models read the value as a Poisson rate in Hz; graded models as an
    // injected current in pA.
    public interface ISensoryInput
    {
        DriveUnit DriveUnit { get; }

        void SetDrive(int cell, float value);

        // The same for every cell of a group.
        void SetDrive(int[] cells, float value);
    }
}
