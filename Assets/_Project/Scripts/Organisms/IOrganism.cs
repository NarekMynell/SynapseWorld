using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms
{
    public interface IOrganism
    {
        int Id { get; }

        SpeciesDefinition Species { get; }

        string Label { get; }

        Vector3 Position { get; }

        Quaternion Rotation { get; }

        // mm/s
        float Speed { get; }

        // Current behaviour in plain words, decoded from the motor program.
        string Behaviour { get; }

        // The stage of life it is in, such as an adult hermaphrodite.
        string Stage { get; }

        // Its condition in a few words, such as having mated; empty when there is nothing to say.
        string Condition { get; }

        Bounds Bounds { get; }

        // Adds the meshes the animal is drawn with, as they are posed now.
        void AppendShapes(List<DrawnShape> shapes);
    }
}
