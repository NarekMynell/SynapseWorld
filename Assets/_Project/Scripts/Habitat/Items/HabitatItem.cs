using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatItem : IOwnedHabitatItem, IHabitatProp
    {
        public HabitatItem(int id, SubstanceDefinition substance, Vector3 position, Vector3 normal, IHabitatItemView view)
        {
            Id = id;
            Substance = substance;
            _placed = position;
            Normal = normal;
            View = view;
        }

        public int Id { get; }

        public SubstanceDefinition Substance { get; }

        private Vector3 _placed;

        public Vector3 Position => View.Position;

        public Vector3 Normal { get; private set; }

        public string Label => Substance.DisplayName;

        public float Radius => Substance.Radius;

        public float Amount { get; private set; } = 1f;

        public IHabitatItemView View { get; }

        public void Dispose() => View.Dispose();

        public void SetCarried(bool carried) => View.SetCarried(carried);

        public void MoveTo(Vector3 point, Vector3 normal)
        {
            _placed = point;
            Normal = normal;
            View.Place(point, normal);
        }

        public void Consume(float fraction)
        {
            Amount = Mathf.Max(0f, Amount - Mathf.Max(0f, fraction));
            View.ShowAmount(Amount);
        }
    }
}
