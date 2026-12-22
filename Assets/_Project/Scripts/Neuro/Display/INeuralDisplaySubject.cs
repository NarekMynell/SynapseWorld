using SynapseWorld.Neuro.Logic;
using UnityEngine;

namespace SynapseWorld.Neuro.Display
{
    public interface INeuralDisplaySubject
    {
        INeuralReadout Readout { get; }

        Matrix4x4 BodyToWorld { get; }

        Bounds WorldBounds { get; }

        // The axis of a soft body, which its cells and fibres follow: fills the buffer from the head to the tail with
        // places in the world, the radius of the body there in w, and returns how many. A rigid body has none and is
        // placed by BodyToWorld.
        int Axis(Vector4[] nodes);

        // Where that axis runs in the frame of the reconstruction: z of its head, its length toward the tail, and how
        // many body radii one unit across is.
        Vector3 AxisFrame { get; }
    }
}
