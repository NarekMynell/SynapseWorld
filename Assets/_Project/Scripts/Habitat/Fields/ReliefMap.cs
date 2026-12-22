using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal sealed class ReliefMap : IReliefMap
    {
        private const float CellSize = 2f;

        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private readonly List<Vector3> _centres = new List<Vector3>();
        private readonly List<Vector2> _sizes = new List<Vector2>();

        public float Tallest { get; private set; }

        public void Add(Vector3 centre, float radius, float halfHeight)
        {
            // A bump touches the ground, so all of it can stand above it and no more than that.
            Tallest = Mathf.Max(Tallest, 2f * halfHeight);
            var index = _centres.Count;
            _centres.Add(centre);
            _sizes.Add(new Vector2(radius, halfHeight));
            var minX = Mathf.FloorToInt((centre.x - radius) / CellSize);
            var maxX = Mathf.FloorToInt((centre.x + radius) / CellSize);
            var minZ = Mathf.FloorToInt((centre.z - radius) / CellSize);
            var maxZ = Mathf.FloorToInt((centre.z + radius) / CellSize);
            for (var x = minX; x <= maxX; x++)
            {
                for (var z = minZ; z <= maxZ; z++)
                {
                    var key = Key(x, z);
                    if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<int>(4);
                    list.Add(index);
                }
            }
        }

        public float Top(float x, float z, float ground)
        {
            if (!_cells.TryGetValue(Key(Mathf.FloorToInt(x / CellSize), Mathf.FloorToInt(z / CellSize)), out var list)) return ground;
            var top = ground;
            for (var i = 0; i < list.Count; i++)
            {
                var c = _centres[list[i]];
                var size = _sizes[list[i]];
                var dx = x - c.x;
                var dz = z - c.z;
                var d2 = (dx * dx + dz * dz) / (size.x * size.x);
                if (d2 >= 1f) continue;
                var h = c.y + size.y * Mathf.Sqrt(1f - d2);
                if (h > top) top = h;
            }

            return top;
        }

        public void Clear()
        {
            _cells.Clear();
            _centres.Clear();
            _sizes.Clear();
            Tallest = 0f;
        }

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
    }
}
