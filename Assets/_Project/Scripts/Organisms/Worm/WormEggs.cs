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
    // The eggs worms have laid, where they lie: 50 by 30 micrometres each, drawn together. They are kept in a fixed store;
    // when it is full the oldest give up their place. An egg takes about ten hours to hatch at 20 C, and what hatches has
    // no connectome of the whole body to run on, so the eggs stay eggs.
    internal sealed class WormEggs : IEggGround, ISimulationStep, IDisposable
    {
        private const int Batch = 1023;
        private const int Batches = 4;
        private static readonly Vector3 Radii = new Vector3(0.015f, 0.015f, 0.025f);

        private readonly ISurface _surface;
        private readonly Matrix4x4[][] _eggs = new Matrix4x4[Batches][];
        private readonly Mesh _mesh;
        private readonly RenderParams _draw;
        private int _next;

        public WormEggs(IOrganismMaterials materials, ISurface surface)
        {
            _surface = surface;
            _mesh = MeshKit.Ellipsoid(Radii, 12, 8);
            _mesh.name = "Worm egg";
            _draw = new RenderParams(materials.Egg) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
        }

        public int Count { get; private set; }

        public SimulationPhase Phase => SimulationPhase.Presentation;

        public void Lay(Vector3 position, Vector3 along)
        {
            along.y = 0f;
            if (along.sqrMagnitude < 1e-10f) along = Vector3.forward;
            position.y = _surface.Ground(position, 0.5f) + Radii.x;
            var batch = _next / Batch;
            _eggs[batch] ??= new Matrix4x4[Batch];
            _eggs[batch][_next % Batch] = Matrix4x4.TRS(position, Quaternion.LookRotation(along.normalized, Vector3.up), Vector3.one);
            _next = (_next + 1) % (Batch * Batches);
            Count = Mathf.Min(Count + 1, Batch * Batches);
        }

        public void Advance(float seconds)
        {
            for (var b = 0; b * Batch < Count; b++)
                Graphics.RenderMeshInstanced(_draw, _mesh, 0, _eggs[b], Mathf.Min(Batch, Count - b * Batch));
        }

        public void Dispose() => _mesh.SafeDestroy();
    }
}
