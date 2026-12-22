using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer.Unity;

namespace SynapseWorld.Habitat.Building
{
    // Draws every scattered instance set with GPU instancing, skipping batches outside the camera frustum.
    internal sealed class ScatterRenderer : IInstancedScatter, ILateTickable, IDisposable
    {
        private const float CellSize = 30f;
        private const float NearDistance = 22f;

        private readonly List<ScatterBatch> _batches = new List<ScatterBatch>();
        private readonly Plane[] _planes = new Plane[6];
        private readonly Camera _camera;

        public ScatterRenderer(Camera camera) => _camera = camera;

        public ScatterSlot[] Add(Mesh mesh, Material material, List<Matrix4x4> matrices, List<Vector4> colours, List<Vector4> parameters,
            ShadowCastingMode shadows, Bounds? movableWithin = null, Mesh near = null)
        {
            var slots = new ScatterSlot[matrices.Count];
            if (matrices.Count == 0) return slots;
            var order = new int[matrices.Count];
            for (var i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => CellKey(matrices[a]).CompareTo(CellKey(matrices[b])));

            for (var start = 0; start < order.Length; start += ScatterBatch.MaxInstances)
            {
                var count = Mathf.Min(ScatterBatch.MaxInstances, order.Length - start);
                var m = new Matrix4x4[count];
                var c = new Vector4[count];
                var p = new Vector4[count];
                for (var k = 0; k < count; k++)
                {
                    var source = order[start + k];
                    m[k] = matrices[source];
                    c[k] = colours[source];
                    p[k] = parameters[source];
                }

                var batch = new ScatterBatch(mesh, material, m, c, p, shadows, movableWithin, near);
                _batches.Add(batch);
                for (var k = 0; k < count; k++) slots[order[start + k]] = new ScatterSlot(batch, k);
            }

            return slots;
        }

        public void LateTick()
        {
            if (_camera == null || !_camera.isActiveAndEnabled) return;
            GeometryUtility.CalculateFrustumPlanes(_camera, _planes);
            for (var i = 0; i < _batches.Count; i++)
            {
                var batch = _batches[i];
                if (!GeometryUtility.TestPlanesAABB(_planes, batch.Bounds)) continue;
                var close = batch.Near != null && batch.Place.SqrDistance(_camera.transform.position) < NearDistance * NearDistance;
                Graphics.RenderMeshPrimitives(batch.Parameters, close ? batch.Near : batch.Mesh, 0, batch.Count);
            }
        }

        public void Dispose()
        {
            foreach (var batch in _batches) batch.Dispose();
            _batches.Clear();
        }

        private static int CellKey(Matrix4x4 m)
        {
            var x = Mathf.FloorToInt(m.m03 / CellSize) + 64;
            var z = Mathf.FloorToInt(m.m23 / CellSize) + 64;
            return x * 256 + z;
        }
    }
}
