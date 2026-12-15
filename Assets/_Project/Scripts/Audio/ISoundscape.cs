namespace SynapseWorld.Audio
{
    public interface ISoundscape
    {
        float Volume { get; set; }

        // Plays substrate- and water-borne vibrations of the animals, shifted into the audible range, like a contact
        // microphone or hydrophone with a frequency multiplier.
        bool BioacousticMonitor { get; set; }
    }
}
