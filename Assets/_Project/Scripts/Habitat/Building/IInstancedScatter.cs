using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Building
{
    internal interface IInstancedScatter
    {
        // Splits the instances into spatially compact batches and draws them every frame from now on.
        void Add(Mesh mesh, Material material, List<Matrix4x4> matrices, List<Vector4> colours, List<Vector4> parameters, ShadowCastingMode shadows);
    }
}
