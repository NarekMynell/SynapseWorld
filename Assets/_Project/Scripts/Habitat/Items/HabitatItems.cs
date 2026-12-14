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
        private readonly List<IHabitatItem> _items = new List<IHabitatItem>();
        private readonly IHabitatItemFactory _factory;
        private readonly IPublisher<ItemPlaced> _placed;
        private readonly SubstanceDefinition[] _catalog;
        private int _nextId = 1;

        public HabitatItems(HabitatConfig config, IHabitatItemFactory factory, IPublisher<ItemPlaced> placed)
        {
            _factory = factory;
            _placed = placed;
            _catalog = config.Catalog;
        }

        public IReadOnlyList<IHabitatItem> Items => _items;

        public IReadOnlyList<SubstanceDefinition> Catalog => _catalog;

        public IHabitatItem Place(SubstanceDefinition substance, Vector3 position, Vector3 normal)
        {
            if (substance == null) throw new ArgumentNullException(nameof(substance));
            var view = _factory.Create(substance, position, normal);
            var item = new HabitatItem(_nextId++, substance, position, normal, view);
            view.Bind(item);
            _items.Add(item);
            _placed.Publish(new ItemPlaced(item));
            return item;
        }

        public void Remove(IHabitatItem item)
        {
            if (!(item is HabitatItem owned) || !_items.Remove(item)) return;
            owned.View.Dispose();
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
            for (var i = 0; i < _items.Count; i++) ((HabitatItem)_items[i]).View.Dispose();
            _items.Clear();
        }
    }
}
