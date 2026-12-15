using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatProps : IHabitatProps, IPropRegistry
    {
        private readonly Dictionary<Collider, IHabitatProp> _byCollider = new Dictionary<Collider, IHabitatProp>();

        public bool TryFind(Collider collider, out IHabitatProp prop) => _byCollider.TryGetValue(collider, out prop);

        public void Register(Collider collider, IHabitatProp prop) => _byCollider[collider] = prop;

        public void Unregister(Collider collider) => _byCollider.Remove(collider);
    }
}
