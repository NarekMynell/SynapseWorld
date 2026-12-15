using SynapseWorld.Core.Mathematics;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Ground relief of the paludarium: soil rising toward the back, gentle hummocks, and a seawater pool basin.
    internal sealed class HabitatLayout : IHabitatLayout
    {
        private readonly HabitatConfig _config;
        private readonly float _offsetA;
        private readonly float _offsetB;

        public HabitatLayout(HabitatConfig config)
        {
            _config = config;
            var size = config.InteriorSize;
            Interior = new Bounds(new Vector3(0f, size.y * 0.5f, 0f), size);
            PoolCentre = new Vector3(config.PoolCentre.x, 0f, config.PoolCentre.y);
            PoolRadii = config.PoolRadii;
            WaterLevel = config.SoilDepth - config.WaterBelowGround;
            _offsetA = (config.Seed % 997) * 0.37f;
            _offsetB = (config.Seed % 389) * 0.71f;
        }

        public Bounds Interior { get; }

        public Vector3 PoolCentre { get; }

        public Vector2 PoolRadii { get; }

        public float WaterLevel { get; }

        public float GroundHeight(float x, float z)
        {
            var halfZ = Interior.extents.z;
            var land = _config.SoilDepth
                       + 9f * Mathf.SmoothStep(0f, 1f, (z + halfZ) / (2f * halfZ)) - 3f
                       + 4.5f * (Mathf.PerlinNoise(x * 0.016f + _offsetA, z * 0.016f + _offsetB) - 0.5f) * 2f
                       + 1.4f * (Mathf.PerlinNoise(x * 0.07f + _offsetB, z * 0.07f + _offsetA) - 0.5f) * 2f;

            var d = PoolDistance(x, z);
            if (d > 1.35f) return land;
            var bottom = WaterLevel - _config.PoolDepth + 2.5f * Mathf.PerlinNoise(x * 0.05f + 3.1f, z * 0.05f + 1.7f)
                         + 6f * Curves.Smoothstep(0f, 1f, d);
            return Mathf.Lerp(bottom, land, Curves.Smoothstep(0.82f, 1.35f, d));
        }

        public bool IsInPool(float x, float z) => PoolDistance(x, z) < 1.2f && GroundHeight(x, z) < WaterLevel;

        public bool IsSubmerged(Vector3 position) => position.y < WaterLevel && IsInPool(position.x, position.z);

        private float PoolDistance(float x, float z)
        {
            var dx = (x - PoolCentre.x) / PoolRadii.x;
            var dz = (z - PoolCentre.z) / PoolRadii.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
