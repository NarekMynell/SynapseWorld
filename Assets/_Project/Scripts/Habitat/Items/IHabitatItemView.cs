namespace SynapseWorld.Habitat.Items
{
    public interface IHabitatItemView
    {
        IHabitatItem Item { get; }

        void Bind(IHabitatItem item);

        void ShowAmount(float amount);

        void Dispose();
    }
}
