using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // One animal's body, sensors and motor interface around its nervous system.
    internal interface IOrganismModel : IDisposable
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        float Speed { get; }

        string Behaviour { get; }

        Bounds Bounds { get; }

        float WingbeatFrequency { get; }

        float Footfall { get; }

        IReadOnlyList<SensorReading> Readings { get; }

        IReadOnlyList<NeuralChannel> Channels { get; }

        // Environment to sensory drive.
        void Sense(float seconds);

        // Neural output to motor program to body.
        void Act(float seconds);

        void Touch(Vector3 point, float force);

        bool MapToWorld(Vector3[] bodyPoints, Vector3[] worldPoints, int count);

        Matrix4x4 BodyToWorld { get; }
    }
}
