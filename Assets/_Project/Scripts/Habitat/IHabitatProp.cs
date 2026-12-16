using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Anything in the habitat that can be picked out and moved: a stone, a twig, a leaf, food, a drop.
    public interface IHabitatProp
    {
        string Label { get; }

        // What it is made of, when that is something an animal can taste or smell.
        SubstanceDefinition Substance { get; }

        Vector3 Position { get; }

        // Rough size, millimetres.
        float Radius { get; }

        // Adds the meshes it is drawn with, as they are placed now.
        void AppendShapes(List<DrawnShape> shapes);
    }
}
