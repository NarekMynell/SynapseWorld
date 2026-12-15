using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatItem : IOwnedHabitatItem
    {
        public HabitatItem(int id, SubstanceDefinition substance, Vector3 position, Vector3 normal, IHabitatItemView view)
        {
            Id = id;
            Substance = substance;
            Position = position;
            Normal = normal;
            View = view;
        }

        public int Id { get; }

        public SubstanceDefinition Substance { get; }

        public Vector3 Position { get; }

        public Vector3 Normal { get; }

        public float Amount { get; private set; } = 1f;

        public IHabitatItemView View { get; }

        public void Dispose() => View.Dispose();

        public void Consume(float fraction)
        {
            Amount = Mathf.Max(0f, Amount - Mathf.Max(0f, fraction));
            View.ShowAmount(Amount);
        }
    }
}
