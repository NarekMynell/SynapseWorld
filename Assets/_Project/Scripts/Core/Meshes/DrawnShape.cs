using UnityEngine;

namespace SynapseWorld.Core.Meshes
{
    // One mesh of a visible thing and where it is drawn now.
    public readonly struct DrawnShape
    {
        public DrawnShape(Mesh mesh, Matrix4x4 matrix)
        {
            Mesh = mesh;
            Matrix = matrix;
        }

        public Mesh Mesh { get; }

        public Matrix4x4 Matrix { get; }
    }
}
