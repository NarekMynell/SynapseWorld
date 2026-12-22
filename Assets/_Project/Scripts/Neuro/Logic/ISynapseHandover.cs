namespace SynapseWorld.Neuro.Logic
{
    // A connectome whose chemical connections can be handed to a brain that keeps them elsewhere, on the graphics card:
    // the lists leave main memory, where the fly's take 60 MB, and what the display reads of the wiring stays.
    public interface ISynapseHandover
    {
        // For each cell the one it is most strongly wired to, or -1 where it has no output.
        int[] StrongestPartner { get; }

        // Gives the chemical connections to the caller, each in one word (PackedSynapse), and forgets them.
        void TakeChemical(out int[] rowStart, out int[] packed);
    }
}
