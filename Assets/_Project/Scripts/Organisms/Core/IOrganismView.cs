using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    public interface IOrganismView
    {
        Collider Collider { get; }

        void Present();

        // Adds the meshes it is drawn with, as they are posed now.
        void AppendShapes(List<DrawnShape> shapes);

        void Dispose();
    }
}
