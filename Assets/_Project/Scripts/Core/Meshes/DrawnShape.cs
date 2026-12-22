using UnityEngine;

namespace SynapseWorld.Core.Meshes
{
    // One mesh of a visible thing and where it is drawn now.
    public readonly struct DrawnShape
    {
        public DrawnShape(Mesh mesh, Matrix4x4 matrix, Vector4 tail = default, Vector4[] parts = null)
        {
            Mesh = mesh;
            Matrix = matrix;
            Tail = tail;
            Parts = parts;
        }

        public Mesh Mesh { get; }

        public Matrix4x4 Matrix { get; }

        // How the shader bends the mesh as a tail (SWTail.hlsl); zero for one that is drawn as it is.
        public Vector4 Tail { get; }

        // Where the shader puts the parts the mesh is made of (SWParts.hlsl); null for one that is drawn as it is.
        public Vector4[] Parts { get; }
    }
}
