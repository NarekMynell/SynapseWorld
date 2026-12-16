using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatProps : IHabitatProps, IPropRegistry
    {
        private readonly Dictionary<Collider, IHabitatProp> _byCollider = new Dictionary<Collider, IHabitatProp>();
        private readonly List<IHabitatProp> _all = new List<IHabitatProp>();

        public IReadOnlyList<IHabitatProp> All => _all;

        public bool TryFind(Collider collider, out IHabitatProp prop) => _byCollider.TryGetValue(collider, out prop);

        public void Register(Collider[] shape, IHabitatProp prop)
        {
            _all.Add(prop);
            foreach (var part in shape) _byCollider[part] = prop;
        }

        public void Unregister(Collider[] shape, IHabitatProp prop)
        {
            _all.Remove(prop);
            foreach (var part in shape) _byCollider.Remove(part);
        }
    }
}
