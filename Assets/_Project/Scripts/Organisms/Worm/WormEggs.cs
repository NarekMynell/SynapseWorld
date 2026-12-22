using System;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Worm
{
    // The eggs worms have laid, where they lie: 50 by 30 micrometres each, drawn together. Each keeps how long ago it
    // was fertilised, counted at the pace of 20 C (twice as fast for every 10 C more, like the rest of a worm's life),
    // until it hatches. They are kept in a fixed store; when it is full the oldest gives up its place.
    internal sealed class WormEggs : IEggGround, IEggClutch, ISimulationStep, IDisposable
    {
        private const int Batch = 1023;
        private const int Batches = 4;
        private const int Capacity = Batch * Batches;
        private const float AgeEverySeconds = 1f;
        private static readonly Vector3 Radii = new Vector3(0.015f, 0.015f, 0.025f);

        private readonly ISurface _surface;
        private readonly IClimateReadout _climate;
        private readonly Matrix4x4[][] _eggs = new Matrix4x4[Batches][];
        private readonly float[] _age = new float[Capacity];
        private readonly bool[] _sired = new bool[Capacity];
        private readonly int[] _brood = new int[Capacity];
        private readonly int[] _number = new int[Capacity];
        private readonly Mesh _mesh;
        private readonly RenderParams _draw;
        private float _unaged;
        private int _numbered;

        public WormEggs(IOrganismMaterials materials, ISurface surface, IClimateReadout climate)
        {
            _surface = surface;
            _climate = climate;
            _mesh = MeshKit.Ellipsoid(Radii, 12, 8);
            _mesh.name = "Worm egg";
            _draw = new RenderParams(materials.Egg) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
        }

        public int Count { get; private set; }

        public SimulationPhase Phase => SimulationPhase.Presentation;

        public void Lay(Vector3 position, Vector3 along, float age, bool sired, int brood)
        {
            along.y = 0f;
            if (along.sqrMagnitude < 1e-10f) along = Vector3.forward;
            position.y = _surface.Ground(position, 0.5f) + Radii.x;
            var egg = Count < Capacity ? Count++ : Oldest();
            _eggs[egg / Batch] ??= new Matrix4x4[Batch];
            _eggs[egg / Batch][egg % Batch] = Matrix4x4.TRS(position, Quaternion.LookRotation(along.normalized, Vector3.up), Vector3.one);
            _age[egg] = age;
            _sired[egg] = sired;
            _brood[egg] = brood;
            _number[egg] = ++_numbered;
        }

        public void Age(int brood, float seconds)
        {
            for (var egg = 0; egg < Count; egg++)
                if (_brood[egg] == brood) _age[egg] += seconds;
        }

        public bool TryFindDue(float age, int from, out int place, out LaidEgg egg)
        {
            for (place = from; place < Count; place++)
            {
                if (_age[place] < age) continue;
                egg = new LaidEgg(_number[place], _eggs[place / Batch][place % Batch].GetColumn(3), _sired[place]);
                return true;
            }

            egg = default;
            return false;
        }

        // The last egg takes the place of the one that is gone.
        public void Remove(int number)
        {
            var egg = Array.IndexOf(_number, number, 0, Count);
            if (egg < 0) return;
            var last = --Count;
            if (egg == last) return;
            _eggs[egg / Batch][egg % Batch] = _eggs[last / Batch][last % Batch];
            _age[egg] = _age[last];
            _sired[egg] = _sired[last];
            _brood[egg] = _brood[last];
            _number[egg] = _number[last];
        }

        public void Advance(float seconds)
        {
            _unaged += seconds;
            if (_unaged >= AgeEverySeconds)
            {
                var lived = _unaged * Mathf.Pow(2f, (Mathf.Clamp(_climate.State.AirTemperature, 8f, 32f) - 20f) / 10f);
                for (var egg = 0; egg < Count; egg++) _age[egg] += lived;
                _unaged = 0f;
            }

            for (var b = 0; b * Batch < Count; b++)
                Graphics.RenderMeshInstanced(_draw, _mesh, 0, _eggs[b], Mathf.Min(Batch, Count - b * Batch));
        }

        public void Dispose() => _mesh.SafeDestroy();

        private int Oldest()
        {
            var oldest = 0;
            for (var egg = 1; egg < Count; egg++)
                if (_age[egg] > _age[oldest]) oldest = egg;
            return oldest;
        }
    }
}
