using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Ascarosides on the ground. They do not evaporate: a worm leaves them in the water of the soil, where they spread by
    // diffusion and are slowly lost into the depth and to bacteria. A grid over the tank floor, fine enough for the trail
    // of a crawling worm; the seawater of the pool dilutes what reaches it to nothing. Explicit diffusion with zero-flux
    // walls, stable for the step, over the part of the floor that has received any.
    internal sealed class PheromoneField : IPheromoneRelease, IPheromoneField, ISimulationStep
    {
        // A small molecule in water (ascr#3 is 0.3 kDa), mm²/s.
        private const float Diffusivity = 5e-4f;
        private const float Cell = 0.5f;
        // Depth of wet ground the molecules are dissolved in, mm, and the time over which they are lost from it.
        private const float Depth = 1f;
        private const float LossSeconds = 7200f;
        private const float StepSeconds = 10f;
        // Attomoles in a cell for each nM of concentration.
        private const float AttomolesPerNanomolar = Cell * Cell * Depth * 1000f;

        private readonly int _nx, _nz;
        private readonly Vector3 _origin;
        private readonly bool[] _pool;
        private float[] _amount;
        private float[] _next;
        private int _minX, _maxX, _minZ, _maxZ;
        private bool _any;
        private float _pending;

        public PheromoneField(IHabitatLayout layout)
        {
            var interior = layout.Interior;
            _origin = interior.min;
            _nx = Mathf.Max(2, Mathf.CeilToInt(interior.size.x / Cell));
            _nz = Mathf.Max(2, Mathf.CeilToInt(interior.size.z / Cell));
            _amount = new float[_nx * _nz];
            _next = new float[_nx * _nz];
            _pool = new bool[_nx * _nz];
            for (var z = 0; z < _nz; z++)
            for (var x = 0; x < _nx; x++)
                _pool[z * _nx + x] = layout.IsInPool(_origin.x + (x + 0.5f) * Cell, _origin.z + (z + 0.5f) * Cell);
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Release(Vector3 position, float attomoles)
        {
            if (!(attomoles > 0f)) return;
            var x = Mathf.Clamp((position.x - _origin.x) / Cell - 0.5f, 0f, _nx - 1.001f);
            var z = Mathf.Clamp((position.z - _origin.z) / Cell - 0.5f, 0f, _nz - 1.001f);
            var ix = (int)x;
            var iz = (int)z;
            var fx = x - ix;
            var fz = z - iz;
            Add(ix, iz, attomoles * (1f - fx) * (1f - fz));
            Add(ix + 1, iz, attomoles * fx * (1f - fz));
            Add(ix, iz + 1, attomoles * (1f - fx) * fz);
            Add(ix + 1, iz + 1, attomoles * fx * fz);
        }

        public float Concentration(Vector3 position)
        {
            if (!_any) return 0f;
            var x = Mathf.Clamp((position.x - _origin.x) / Cell - 0.5f, 0f, _nx - 1.001f);
            var z = Mathf.Clamp((position.z - _origin.z) / Cell - 0.5f, 0f, _nz - 1.001f);
            var ix = (int)x;
            var iz = (int)z;
            var fx = x - ix;
            var fz = z - iz;
            var i = iz * _nx + ix;
            var near = Mathf.Lerp(_amount[i], _amount[i + 1], fx);
            var far = Mathf.Lerp(_amount[i + _nx], _amount[i + _nx + 1], fx);
            return Mathf.Lerp(near, far, fz) / AttomolesPerNanomolar;
        }

        public void Advance(float seconds)
        {
            _pending += seconds;
            var guard = 0;
            while (_pending >= StepSeconds && guard++ < 4)
            {
                Step(StepSeconds);
                _pending -= StepSeconds;
            }

            if (guard >= 4) _pending = 0f;
        }

        private void Add(int x, int z, float attomoles)
        {
            var i = z * _nx + x;
            if (_pool[i] || attomoles <= 0f) return;
            _amount[i] += attomoles;
            if (!_any)
            {
                _minX = _maxX = x;
                _minZ = _maxZ = z;
                _any = true;
                return;
            }

            _minX = Mathf.Min(_minX, x);
            _maxX = Mathf.Max(_maxX, x);
            _minZ = Mathf.Min(_minZ, z);
            _maxZ = Mathf.Max(_maxZ, z);
        }

        // One explicit step over the part of the floor that holds any, grown by a cell so that it can spread outward.
        // The box only grows, so the two buffers agree outside it and can be swapped.
        private void Step(float dt)
        {
            if (!_any) return;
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
                    if (_pool[i])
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

        private float Neighbour(int i) => _pool[i] ? 0f : _amount[i];
    }
}
