using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The body as its own muscles bend it and its stretch receptors feel it.
    internal interface IWormPosture
    {
        // Length of body between two neighbouring joints, mm.
        float Spacing { get; }

        // Bend the muscles ask of each joint, radians, and how hard they pull toward it.
        float[] Rest { get; }

        float[] Firmness { get; }

        Vector3 Heading { get; }

        // Bend of the body at a joint, radians per mm; positive turns left on the way to the tail, seen from above.
        float Curvature(int node);

        // Level direction of the body at a node, toward the head.
        Vector3 AxisAt(int node);

        // Drag across the body for each millimetre of it, and how many times less it is along the body.
        void SetMedium(float dragNormal, float ratio);
    }
}
