using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Building
{
    // One instanced draw: up to MaxInstances copies of a mesh, each with its place, a tint and a seed. What the shader
    // needs of an instance lies in a buffer on the graphics card: it is sent there once, and again only for an instance
    // that is moved, instead of with every frame.
    internal sealed class ScatterBatch : IScatterInstances, IDisposable
    {
        public const int MaxInstances = 500;

        private static readonly int ScatterId = Shader.PropertyToID("_SWScatter");

        private readonly Instance[] _instances;
        private readonly GraphicsBuffer _buffer;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        // A batch whose instances can be moved is given bounds it can never leave.
        public ScatterBatch(Mesh mesh, Material material, Matrix4x4[] matrices, Vector4[] colours, Vector4[] parameters, ShadowCastingMode shadows,
            Bounds? fixedBounds = null, Mesh near = null)
        {
            Near = near;
            Mesh = mesh;
            _instances = new Instance[matrices.Length];
            for (var i = 0; i < matrices.Length; i++) _instances[i] = new Instance(matrices[i], colours[i], parameters[i]);
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _instances.Length, Marshal.SizeOf<Instance>());
            _buffer.SetData(_instances);
            _properties.SetBuffer(ScatterId, _buffer);
            var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.zero);
            for (var i = 1; i < matrices.Length; i++) bounds.Encapsulate((Vector3)matrices[i].GetColumn(3));
            Place = bounds;
            bounds.Expand(mesh.bounds.size.magnitude * 3f);
            Bounds = fixedBounds ?? bounds;
            Parameters = new RenderParams(material)
            {
                matProps = _properties,
                shadowCastingMode = shadows,
                receiveShadows = true,
                layer = LayerMask.NameToLayer(HabitatLayers.Habitat),
                worldBounds = Bounds,
            };
        }

        public int Count => _instances.Length;

        public Mesh Mesh { get; }

        // Drawn instead of it from close by; null when there is only one.
        public Mesh Near { get; }

        // The space its instances stand in.
        public Bounds Place { get; }

        public RenderParams Parameters { get; }

        public Bounds Bounds { get; }

        public void SetMatrix(int index, Matrix4x4 matrix)
        {
            _instances[index] = new Instance(matrix, _instances[index].Colour, _instances[index].Parameters);
            _buffer.SetData(_instances, index, index, 1);
        }

        public void Dispose() => _buffer.Dispose();

        // As the shader reads it (SWInstances.hlsl): 160 bytes.
        [StructLayout(LayoutKind.Sequential)]
        private readonly struct Instance
        {
            public readonly Matrix4x4 ToWorld;
            public readonly Matrix4x4 ToObject;
            public readonly Vector4 Colour;
            public readonly Vector4 Parameters;

            public Instance(Matrix4x4 toWorld, Vector4 colour, Vector4 parameters)
            {
                ToWorld = toWorld;
                ToObject = toWorld.inverse;
                Colour = colour;
                Parameters = parameters;
            }
        }
    }
}
