namespace SynapseWorld.Organisms
{
    // Taking an animal's life a day on, for the animals whose days matter here and are too long to wait for.
    public interface IAgeing
    {
        bool Ages(IOrganism animal);

        void LetDayPass(IOrganism animal);
    }
}
