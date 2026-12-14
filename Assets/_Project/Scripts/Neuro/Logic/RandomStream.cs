namespace SynapseWorld.Neuro.Logic
{
    // xoshiro128** — small, fast and deterministic for a given seed.
    internal sealed class RandomStream
    {
        private uint _s0, _s1, _s2, _s3;

        public RandomStream(uint seed)
        {
            var z = seed == 0 ? 0x9E3779B9u : seed;
            _s0 = SplitMix(ref z);
            _s1 = SplitMix(ref z);
            _s2 = SplitMix(ref z);
            _s3 = SplitMix(ref z);
        }

        // Uniform in [0, 1).
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public uint NextUInt()
        {
            var result = Rotate(_s1 * 5, 7) * 9;
            var t = _s1 << 9;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = Rotate(_s3, 11);
            return result;
        }

        private static uint Rotate(uint x, int k) => (x << k) | (x >> (32 - k));

        private static uint SplitMix(ref uint state)
        {
            state += 0x9E3779B9u;
            var z = state;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            return z ^ (z >> 16);
        }
    }
}
