using System;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Organisms.Fly
{
    // The eggs flies have laid, where they lie: half a millimetre long, white, with two filaments at the head end that
    // stay above the food and let the egg breathe. A fertilised egg hatches after 22 hours at 25 C (twice as fast for
    // every 10 C more); what is left is its empty shell. The maggot that leaves it has a nervous system and a body of its
    // own, and is not in this simulator. The store is fixed; when it is full the oldest egg gives up its place.
    internal sealed class FlyEggs : IFlyEggGround, ISimulationStep, IDisposable
    {
        private const int Capacity = 1023;
        private const float HatchSeconds = 79200f;
        private const float AgeEverySeconds = 1f;
        // How steeply an egg sticks in the food, degrees, and how much of its length is under the surface.
        private const float Slope = 35f;
        private const float Sunk = 0.42f;
        private static readonly Vector3 Radii = new Vector3(0.09f, 0.085f, 0.255f);

        private readonly ISurface _surface;
        private readonly IClimateReadout _climate;
        private readonly Matrix4x4[] _eggs = new Matrix4x4[Capacity];
        private readonly Matrix4x4[] _shells = new Matrix4x4[Capacity];
        private readonly Matrix4x4[] _places = new Matrix4x4[Capacity];
        private readonly float[] _age = new float[Capacity];
        private readonly bool[] _fertilised = new bool[Capacity];
        private readonly Mesh _mesh;
        private readonly RenderParams _draw;
        private float _unaged;
        private int _whole, _empty;
        private bool _sorted = true;

        public FlyEggs(IOrganismMaterials materials, ISurface surface, IClimateReadout climate)
        {
            _surface = surface;
            _climate = climate;
            _mesh = Shape();
            _draw = new RenderParams(materials.FlyEgg) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
        }

        public int Count { get; private set; }

        public SimulationPhase Phase => SimulationPhase.Presentation;

        public void Lay(Vector3 position, Vector3 along, bool fertilised)
        {
            along.y = 0f;
            if (along.sqrMagnitude < 1e-10f) along = Vector3.forward;
            position.y = _surface.Ground(position, 0.8f);
            var egg = Count < Capacity ? Count++ : Oldest();
            // Hind end down in the food, head end with its filaments up.
            var turn = Quaternion.LookRotation(along.normalized, Vector3.up) * Quaternion.Euler(-Slope, 0f, 0f);
            _places[egg] = Matrix4x4.TRS(position + turn * Vector3.forward * (Radii.z * (1f - 2f * Sunk)), turn, Vector3.one);
            _age[egg] = 0f;
            _fertilised[egg] = fertilised;
            _sorted = false;
        }

        public void Advance(float seconds)
        {
            _unaged += seconds;
            if (_unaged >= AgeEverySeconds)
            {
                var lived = _unaged * Mathf.Pow(2f, (Mathf.Clamp(_climate.State.AirTemperature, 12f, 32f) - 25f) / 10f);
                for (var egg = 0; egg < Count; egg++)
                {
                    var before = _age[egg];
                    _age[egg] += lived;
                    if (_fertilised[egg] && before < HatchSeconds && _age[egg] >= HatchSeconds) _sorted = false;
                }

                _unaged = 0f;
            }

            if (!_sorted) Sort();
            if (_whole > 0) Graphics.RenderMeshInstanced(_draw, _mesh, 0, _eggs, _whole);
            if (_empty > 0) Graphics.RenderMeshInstanced(_draw, _mesh, 0, _shells, _empty);
        }

        public void Dispose() => _mesh.SafeDestroy();

        // An empty shell lies collapsed.
        private void Sort()
        {
            _whole = _empty = 0;
            for (var egg = 0; egg < Count; egg++)
            {
                if (_fertilised[egg] && _age[egg] >= HatchSeconds) _shells[_empty++] = _places[egg] * Matrix4x4.Scale(new Vector3(1f, 0.35f, 1f));
                else _eggs[_whole++] = _places[egg];
            }

            _sorted = true;
        }

        private int Oldest()
        {
            var oldest = 0;
            for (var egg = 1; egg < Count; egg++)
                if (_age[egg] > _age[oldest]) oldest = egg;
            return oldest;
        }

        private static Mesh Shape()
        {
            var body = MeshKit.Ellipsoid(Radii, 20, 12);
            var filaments = new Mesh[2];
            const int steps = 9;
            for (var side = 0; side < 2; side++)
            {
                // Each filament leaves the back of the egg near its head end, rises in a bow and ends in a small paddle.
                var x = side == 0 ? -0.03f : 0.03f;
                var path = new Vector3[steps];
                var radii = new float[steps];
                for (var i = 0; i < steps; i++)
                {
                    var t = i / (steps - 1f);
                    path[i] = new Vector3(x * (1f + 1.6f * t), 0.055f + 0.10f * Mathf.Sin(t * Mathf.PI * 0.5f), 0.16f + 0.27f * t);
                    radii[i] = Mathf.Lerp(0.008f, 0.006f, t) + 0.006f * Mathf.SmoothStep(0.7f, 1f, t);
                }

                filaments[side] = MeshKit.Tube(path, radii, 6);
            }

            var whole = MeshKit.Combine(new[] { body, filaments[0], filaments[1] }, new[] { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity }, "Fly egg");
            body.SafeDestroy();
            filaments[0].SafeDestroy();
            filaments[1].SafeDestroy();
            return whole;
        }
    }
}
