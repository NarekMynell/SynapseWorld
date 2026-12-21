using System.Collections.Generic;
using SynapseWorld.Simulation;
using Unity.IL2CPP.CompilerServices;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Ascarosides on the ground. They do not evaporate: a worm leaves them in the film of water it lies in, and from
    // there they spread by diffusion, sideways over the ground and down into its water. A fresh trail is a line as narrow
    // as the worm, at the surface where a passing nose meets it; it widens and sinks as it ages. While young, each deposit
    // is followed on its own and its concentration at the surface is exact for an instantaneous source on the boundary of
    // wet ground below (a half-space; Crank 1975); deposits of like place and age are pooled as they spread. Once one has
    // spread through the wet layer, and so far sideways that a cell of the grid is fine enough for it, the grid over the
    // floor takes it over, with zero-flux walls; the seawater of the pool dilutes what reaches it to nothing.
    internal sealed class PheromoneField : IPheromoneRelease, IPheromoneField, ISimulationStep
    {
        // A small molecule in water (ascr#3 is 0.3 kDa), mm²/s.
        private const float Diffusivity = 5e-4f;
        // Depth of wet ground the molecules spread into, mm.
        private const float Depth = 1f;
        // Ascarosides are stable molecules, kept for weeks in worm-conditioned water; the time over which living soil
        // removes them is not known and is taken as a day.
        private const float LossSeconds = 86400f;
        // Half the width of the groove a worm lies in, and the film of water over the ground, mm.
        private const float Footprint = 0.03f;
        private const float Film = 0.01f;
        // Grid for deposits older than the hand-over: cell, mm, and step, s.
        private const float Cell = 0.5f;
        private const float StepSeconds = 10f;
        // Volume of wet ground under a cell, mm³; attomoles in a mm³ are pM.
        private const float CellVolume = Cell * Cell * Depth;
        // Deposits are pooled within cells narrower than their spread, which grow as they spread: under 30 s old by
        // 0.05 mm and 4 s of age, then by 0.1 mm and 15 s, and from 2 minutes by 0.25 mm and 60 s. The cell adds its own
        // spread to theirs.
        private const float PoolingSeconds = 0.5f;
        private const float BucketSize = 1f;
        // Reach of a deposit, in standard deviations of its spread: beyond it, under 4 parts in a million of its peak.
        private const float Reach = 5f;

        private readonly IHabitatLayout _layout;
        private readonly Vector3 _origin;
        private readonly float _handOverAge;

        private readonly int _nx, _nz;
        private readonly bool[] _sea;
        private float[] _amount;
        private float[] _next;
        private int _minX, _maxX, _minZ, _maxZ;
        private bool _anyOnGrid;
        private float _pending;

        private readonly int _bx, _bz;
        private readonly int[] _bucketHead;
        private readonly Dictionary<long, int> _pooled = new Dictionary<long, int>();
        private Deposit[] _deposits = new Deposit[512];
        private Kernel[] _kernels = new Kernel[512];
        private int[] _nextInBucket = new int[512];
        private int _count;
        private float _widestReach;
        private double _now;
        private float _sincePooling;

        public PheromoneField(IHabitatLayout layout)
        {
            _layout = layout;
            var interior = layout.Interior;
            _origin = interior.min;
            _handOverAge = (Depth * Depth - Film * Film) / (Mathf.PI * Diffusivity);

            _nx = Mathf.Max(2, Mathf.CeilToInt(interior.size.x / Cell));
            _nz = Mathf.Max(2, Mathf.CeilToInt(interior.size.z / Cell));
            _amount = new float[_nx * _nz];
            _next = new float[_nx * _nz];
            _sea = new bool[_nx * _nz];
            for (var z = 0; z < _nz; z++)
            for (var x = 0; x < _nx; x++)
                _sea[z * _nx + x] = layout.IsInPool(_origin.x + (x + 0.5f) * Cell, _origin.z + (z + 0.5f) * Cell);

            _bx = Mathf.Max(1, Mathf.CeilToInt(interior.size.x / BucketSize));
            _bz = Mathf.Max(1, Mathf.CeilToInt(interior.size.z / BucketSize));
            _bucketHead = new int[_bx * _bz];
            ClearBuckets();
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Release(Vector3 position, float attomoles)
        {
            if (!(attomoles > 0f) || _layout.IsInPool(position.x, position.z)) return;
            var born = (float)_now;
            var key = PoolKey(0, position.x, position.z, born);
            if (_pooled.TryGetValue(key, out var into))
            {
                Absorb(ref _deposits[into], position.x, position.z, attomoles, born);
                _kernels[into] = KernelOf(_deposits[into]);
                return;
            }

            var index = Append(new Deposit { X = position.x, Z = position.z, Amount = attomoles, Born = born, Level = 0 });
            _pooled[key] = index;
        }

        public float Concentration(Vector3 position)
        {
            var picomolar = OnGrid(position) + FromDeposits(position.x, position.z);
            return picomolar / 1000f;
        }

        public void Advance(float seconds)
        {
            _now += seconds;
            _sincePooling += seconds;
            if (_sincePooling >= PoolingSeconds)
            {
                _sincePooling = 0f;
                Pool();
            }
            else
            {
                RefreshKernels();
            }

            _pending += seconds;
            var guard = 0;
            while (_pending >= StepSeconds && guard++ < 4)
            {
                Step(StepSeconds);
                _pending -= StepSeconds;
            }

            if (guard >= 4) _pending = 0f;
        }

        private float FromDeposits(float x, float z)
        {
            if (_count == 0) return 0f;
            var bx = Mathf.FloorToInt((x - _origin.x) / BucketSize);
            var bz = Mathf.FloorToInt((z - _origin.z) / BucketSize);
            var span = Mathf.CeilToInt(_widestReach / BucketSize);
            var sum = 0f;
            for (var j = Mathf.Max(0, bz - span); j <= Mathf.Min(_bz - 1, bz + span); j++)
            for (var i = Mathf.Max(0, bx - span); i <= Mathf.Min(_bx - 1, bx + span); i++)
            {
                for (var d = _bucketHead[j * _bx + i]; d >= 0; d = _nextInBucket[d])
                {
                    var dx = x - _deposits[d].X;
                    var dz = z - _deposits[d].Z;
                    var r2 = dx * dx + dz * dz;
                    var k = _kernels[d];
                    if (r2 < k.Reach2) sum += k.Peak * Mathf.Exp(-r2 * k.Falloff);
                }
            }

            return sum;
        }

        // Variance of a deposit across the ground, mm²: its footprint, 2Dt of diffusion and the cell it was pooled in.
        private float Spread(in Deposit deposit)
        {
            var age = Mathf.Max(0f, (float)_now - deposit.Born);
            var pool = PoolCell(deposit.Level);
            return Footprint * Footprint + 2f * Diffusivity * age + pool * pool / 12f;
        }

        // The shape of a deposit at its age: spread sideways, and down by √(πDt) until the wet layer is full.
        private Kernel KernelOf(in Deposit deposit)
        {
            var age = Mathf.Max(0f, (float)_now - deposit.Born);
            var spread = Spread(deposit);
            var depth = Mathf.Min(Depth, Mathf.Sqrt(Film * Film + Mathf.PI * Diffusivity * age));
            var reach = Reach * Mathf.Sqrt(spread);
            return new Kernel
            {
                Peak = deposit.Amount / (2f * Mathf.PI * spread * depth),
                Falloff = 0.5f / spread,
                Reach2 = reach * reach,
            };
        }

        private void RefreshKernels()
        {
            var widest = 0f;
            for (var i = 0; i < _count; i++)
            {
                _kernels[i] = KernelOf(_deposits[i]);
                widest = Mathf.Max(widest, _kernels[i].Reach2);
            }

            _widestReach = Mathf.Sqrt(widest);
        }

        // Hands the old deposits to the grid, pools the rest by place and age, and rebuilds the index.
        private void Pool()
        {
            _pooled.Clear();
            var now = (float)_now;
            for (var i = 0; i < _count; i++)
            {
                ref var d = ref _deposits[i];
                var age = now - d.Born;
                if (age >= _handOverAge)
                {
                    ToGrid(d.X, d.Z, d.Amount * Mathf.Exp(-age / LossSeconds), Spread(d));
                    d.Amount = 0f;
                    continue;
                }

                d.Level = Mathf.Max(d.Level, LevelFor(age));
                var key = PoolKey(d.Level, d.X, d.Z, d.Born);
                if (_pooled.TryGetValue(key, out var into))
                {
                    Absorb(ref _deposits[into], d.X, d.Z, d.Amount, d.Born);
                    d.Amount = 0f;
                }
                else
                {
                    _pooled[key] = i;
                }
            }

            var kept = 0;
            for (var i = 0; i < _count; i++)
                if (_deposits[i].Amount > 0f)
                    _deposits[kept++] = _deposits[i];
            _count = kept;

            // Only the young pool still takes new deposits, until the next pooling.
            _pooled.Clear();
            ClearBuckets();
            for (var i = 0; i < _count; i++)
            {
                if (_deposits[i].Level == 0) _pooled[PoolKey(0, _deposits[i].X, _deposits[i].Z, _deposits[i].Born)] = i;
                Bucket(i);
            }

            RefreshKernels();
        }

        private int Append(Deposit deposit)
        {
            if (_count == _deposits.Length)
            {
                System.Array.Resize(ref _deposits, _count * 2);
                System.Array.Resize(ref _kernels, _count * 2);
                System.Array.Resize(ref _nextInBucket, _count * 2);
            }

            var index = _count++;
            _deposits[index] = deposit;
            _kernels[index] = KernelOf(deposit);
            _widestReach = Mathf.Max(_widestReach, Mathf.Sqrt(_kernels[index].Reach2));
            Bucket(index);
            return index;
        }

        private void Bucket(int index)
        {
            var bx = Mathf.Clamp(Mathf.FloorToInt((_deposits[index].X - _origin.x) / BucketSize), 0, _bx - 1);
            var bz = Mathf.Clamp(Mathf.FloorToInt((_deposits[index].Z - _origin.z) / BucketSize), 0, _bz - 1);
            var b = bz * _bx + bx;
            _nextInBucket[index] = _bucketHead[b];
            _bucketHead[b] = index;
        }

        private void ClearBuckets()
        {
            for (var i = 0; i < _bucketHead.Length; i++) _bucketHead[i] = -1;
        }

        private static void Absorb(ref Deposit into, float x, float z, float amount, float born)
        {
            var total = into.Amount + amount;
            var share = amount / total;
            into.X += (x - into.X) * share;
            into.Z += (z - into.Z) * share;
            into.Born += (born - into.Born) * share;
            into.Amount = total;
        }

        private static int LevelFor(float age) => age < 30f ? 0 : age < 120f ? 1 : 2;

        private static float PoolCell(int level) => level == 0 ? 0.05f : level == 1 ? 0.1f : 0.25f;

        private static float PoolWindow(int level) => level == 0 ? 4f : level == 1 ? 15f : 60f;

        private long PoolKey(int level, float x, float z, float born)
        {
            var size = PoolCell(level);
            var cx = (long)Mathf.FloorToInt((x - _origin.x) / size) & 0xFFFFF;
            var cz = (long)Mathf.FloorToInt((z - _origin.z) / size) & 0xFFFFF;
            var window = (long)Mathf.FloorToInt(born / PoolWindow(level)) & 0xFFFFF;
            return ((long)level << 60) | (window << 40) | (cx << 20) | cz;
        }

        private float OnGrid(Vector3 position)
        {
            if (!_anyOnGrid) return 0f;
            var x = Mathf.Clamp((position.x - _origin.x) / Cell - 0.5f, 0f, _nx - 1.001f);
            var z = Mathf.Clamp((position.z - _origin.z) / Cell - 0.5f, 0f, _nz - 1.001f);
            var ix = (int)x;
            var iz = (int)z;
            var fx = x - ix;
            var fz = z - iz;
            var i = iz * _nx + ix;
            var near = Mathf.Lerp(_amount[i], _amount[i + 1], fx);
            var far = Mathf.Lerp(_amount[i + _nx], _amount[i + _nx + 1], fx);
            return Mathf.Lerp(near, far, fz) / CellVolume;
        }

        // A deposit goes to the grid as the spread it has, cell by cell; what falls on the pool is lost to it.
        private void ToGrid(float px, float pz, float attomoles, float spread)
        {
            if (!(attomoles > 0f)) return;
            var reach = Mathf.CeilToInt(3f * Mathf.Sqrt(spread) / Cell);
            var cx = Mathf.Clamp(Mathf.FloorToInt((px - _origin.x) / Cell), 0, _nx - 1);
            var cz = Mathf.Clamp(Mathf.FloorToInt((pz - _origin.z) / Cell), 0, _nz - 1);
            var x0 = Mathf.Max(0, cx - reach);
            var x1 = Mathf.Min(_nx - 1, cx + reach);
            var z0 = Mathf.Max(0, cz - reach);
            var z1 = Mathf.Min(_nz - 1, cz + reach);
            var falloff = 0.5f / spread;
            var total = 0f;
            for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
                total += Weight(x, z, px, pz, falloff);
            if (!(total > 0f)) return;
            for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
                AddToCell(x, z, attomoles * Weight(x, z, px, pz, falloff) / total);
        }

        private float Weight(int x, int z, float px, float pz, float falloff)
        {
            var dx = _origin.x + (x + 0.5f) * Cell - px;
            var dz = _origin.z + (z + 0.5f) * Cell - pz;
            return Mathf.Exp(-(dx * dx + dz * dz) * falloff);
        }

        private void AddToCell(int x, int z, float attomoles)
        {
            var i = z * _nx + x;
            if (_sea[i] || attomoles <= 0f) return;
            _amount[i] += attomoles;
            if (!_anyOnGrid)
            {
                _minX = _maxX = x;
                _minZ = _maxZ = z;
                _anyOnGrid = true;
                return;
            }

            _minX = Mathf.Min(_minX, x);
            _maxX = Mathf.Max(_maxX, x);
            _minZ = Mathf.Min(_minZ, z);
            _maxZ = Mathf.Max(_maxZ, z);
        }

        // One explicit step over the part of the floor that holds any, grown by a cell so that it can spread outward.
        // The box only grows, so the two buffers agree outside it and can be swapped.
        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void Step(float dt)
        {
            if (!_anyOnGrid) return;
            _minX = Mathf.Max(0, _minX - 1);
            _maxX = Mathf.Min(_nx - 1, _maxX + 1);
            _minZ = Mathf.Max(0, _minZ - 1);
            _maxZ = Mathf.Min(_nz - 1, _maxZ + 1);
            var rate = Diffusivity * dt / (Cell * Cell);
            var keep = Mathf.Exp(-dt / LossSeconds);
            for (var z = _minZ; z <= _maxZ; z++)
            {
                var row = z * _nx;
                for (var x = _minX; x <= _maxX; x++)
                {
                    var i = row + x;
                    if (_sea[i])
                    {
                        _next[i] = 0f;
                        continue;
                    }

                    var here = _amount[i];
                    // Zero flux at the glass; the pool takes up whatever reaches it.
                    var west = x > 0 ? Neighbour(i - 1) : here;
                    var east = x < _nx - 1 ? Neighbour(i + 1) : here;
                    var south = z > 0 ? Neighbour(i - _nx) : here;
                    var north = z < _nz - 1 ? Neighbour(i + _nx) : here;
                    _next[i] = (here + rate * (west + east + south + north - 4f * here)) * keep;
                }
            }

            (_amount, _next) = (_next, _amount);
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private float Neighbour(int i) => _sea[i] ? 0f : _amount[i];

        private struct Deposit
        {
            public float X;
            public float Z;
            public float Amount;
            public float Born;
            public int Level;
        }

        private struct Kernel
        {
            public float Peak;
            public float Falloff;
            public float Reach2;
        }
    }
}
