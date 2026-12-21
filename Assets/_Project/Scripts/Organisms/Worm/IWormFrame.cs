using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The body of a worm as whatever touches it finds it: where it lies, how thick it is, and that it pushes back.
    internal interface IWormFrame
    {
        Vector3[] Nodes { get; }

        float[] Radii { get; }

        // How far each node is raised onto another body, 0..1.
        float[] Lift { get; }

        // What the body rests on under each node, mm: the ground, or the back of another body.
        float[] Support { get; }

        float Length { get; }

        Vector3 Centre { get; }

        // The point of the centreline nearest to a point, on the level; returns the level distance to it.
        float Nearest(Vector3 from, out int segment, out float along, out Vector3 on, out float radius);

        // A level force on a node.
        void Push(int node, float x, float z);

        // Something solid in the way of a node, along a level direction and this deep.
        void Press(int node, float nx, float nz, float depth, float stiffness);

        // A spring that draws a node by a level offset.
        void Draw(int node, float x, float z, float stiffness);
    }
}
