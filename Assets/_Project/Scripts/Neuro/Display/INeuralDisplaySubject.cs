using SynapseWorld.Neuro.Logic;
using UnityEngine;

namespace SynapseWorld.Neuro.Display
{
    public interface INeuralDisplaySubject
    {
        INeuralReadout Readout { get; }

        Matrix4x4 BodyToWorld { get; }

        Bounds WorldBounds { get; }

        // Soft bodies place their cells along the bent body; rigid bodies return false and use BodyToWorld.
        bool MapToWorld(Vector3[] bodyPoints, Vector3[] worldPoints, int count);
    }
}
