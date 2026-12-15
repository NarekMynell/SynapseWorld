using System;
using System.Collections.Generic;
using MessagePipe;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Messages;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatItems : IHabitatItems, IDisposable
    {
        private readonly List<IOwnedHabitatItem> _items = new List<IOwnedHabitatItem>();
        private readonly IHabitatItemFactory _factory;
        private readonly IPublisher<ItemPlaced> _placed;
        private readonly IPropRegistry _props;
        private readonly SubstanceDefinition[] _catalog;
        private int _nextId = 1;

        public HabitatItems(HabitatConfig config, IHabitatItemFactory factory, IPublisher<ItemPlaced> placed, IPropRegistry props)
        {
            _factory = factory;
            _placed = placed;
            _props = props;
            _catalog = config.Catalog;
        }

        public IReadOnlyList<IHabitatItem> Items => _items;

        public IReadOnlyList<SubstanceDefinition> Catalog => _catalog;

        public IHabitatItem Place(SubstanceDefinition substance, Vector3 position, Vector3 normal)
        {
            if (substance == null) throw new ArgumentNullException(nameof(substance));
            var item = _factory.Create(_nextId++, substance, position, normal);
            _items.Add(item);
            if (item is IHabitatProp prop) foreach (var collider in item.View.Colliders) _props.Register(collider, prop);
            _placed.Publish(new ItemPlaced(item));
            return item;
        }

        public void Remove(IHabitatItem item)
        {
            if (!(item is IOwnedHabitatItem owned) || !_items.Remove(owned)) return;
            foreach (var collider in owned.View.Colliders) _props.Unregister(collider);
            owned.Dispose();
        }

        public bool TryFind(Vector3 position, float radius, out IHabitatItem item)
        {
            item = null;
            var best = float.MaxValue;
            for (var i = 0; i < _items.Count; i++)
            {
                var distance = Vector3.Distance(position, _items[i].Position) - _items[i].Substance.Radius;
                if (distance > radius || distance >= best) continue;
                best = distance;
                item = _items[i];
            }

            return item != null;
        }

        public void Dispose()
        {
            for (var i = 0; i < _items.Count; i++) _items[i].Dispose();
            _items.Clear();
        }
    }
}
