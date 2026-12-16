using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Building
{
    internal interface IInstancedScatter
    {
        // Splits the instances into spatially compact batches and draws them every frame from now on. Returns, for each
        // instance in the order given, the batch and index that draw it; pass bounds when instances will be moved, and a
        // finer mesh to draw instead while the camera is right among them.
        ScatterSlot[] Add(Mesh mesh, Material material, List<Matrix4x4> matrices, List<Vector4> colours, List<Vector4> parameters, ShadowCastingMode shadows,
            Bounds? movableWithin = null, Mesh near = null);
    }
}
