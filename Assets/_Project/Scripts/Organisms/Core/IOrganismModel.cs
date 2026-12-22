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

        // The stage of life it is in while that is not yet the one its species is set down at; empty otherwise.
        string Stage { get; }

        // Its condition in a few words, such as having mated; empty when there is nothing to say.
        string Condition { get; }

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

        // The body as a chain of spheres of one radius, for contact with other animals. Fills the buffer and returns
        // how many points it wrote.
        int Outline(Vector3[] points);

        // Radius of those spheres, mm.
        float Girth { get; }

        // See IOrganism.
        float Breadth { get; }

        // Another body is in the way by this much. Animals that crawl over each other ignore it.
        void GiveWay(Vector3 offset);

        // The axis of a soft body for the nervous system inside it; see INeuralDisplaySubject.
        int Axis(Vector4[] nodes);

        Vector3 AxisFrame { get; }

        Matrix4x4 BodyToWorld { get; }
    }
}
