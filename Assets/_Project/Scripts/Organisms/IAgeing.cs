namespace SynapseWorld.Organisms
{
    // Lets a day pass for one animal, for the animals whose days matter here and are too long to wait for.
    public interface IAgeing
    {
        bool Ages(IOrganism animal);

        void LetDayPass(IOrganism animal);
    }
}
