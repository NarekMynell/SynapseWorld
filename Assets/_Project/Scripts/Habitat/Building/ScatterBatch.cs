using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Building
{
    // One instanced draw: up to MaxInstances copies of a mesh with a per-instance tint and seed.
    internal sealed class ScatterBatch
    {
        public const int MaxInstances = 500;

        public ScatterBatch(Mesh mesh, Material material, Matrix4x4[] matrices, Vector4[] colours, Vector4[] parameters, ShadowCastingMode shadows)
        {
            Mesh = mesh;
            Matrices = matrices;
            Properties = new MaterialPropertyBlock();
            Properties.SetVectorArray(InstanceColourId, colours);
            Properties.SetVectorArray(InstanceParamsId, parameters);
            var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.zero);
            for (var i = 1; i < matrices.Length; i++) bounds.Encapsulate((Vector3)matrices[i].GetColumn(3));
            bounds.Expand(mesh.bounds.size.magnitude * 3f);
            Bounds = bounds;
            Parameters = new RenderParams(material)
            {
                matProps = Properties,
                shadowCastingMode = shadows,
                receiveShadows = true,
                layer = LayerMask.NameToLayer(HabitatLayers.Habitat),
                worldBounds = bounds,
            };
        }

        private static readonly int InstanceColourId = Shader.PropertyToID("_InstanceColor");
        private static readonly int InstanceParamsId = Shader.PropertyToID("_InstanceParams");

        public Mesh Mesh { get; }

        public Matrix4x4[] Matrices { get; }

        public MaterialPropertyBlock Properties { get; }

        public RenderParams Parameters { get; }

        public Bounds Bounds { get; }
    }
}
