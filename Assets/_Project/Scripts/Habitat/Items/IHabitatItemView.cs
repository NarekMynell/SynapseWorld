using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IHabitatItemView
    {
        Transform Root { get; }

        // Where the item is now: it moves when it is a solid thing, or lies on one.
        Vector3 Position { get; }

        Collider[] Colliders { get; }

        void ShowAmount(float amount);

        void Lay(Vector3 position, Vector3 normal);

        void AppendShapes(List<DrawnShape> shapes);

        void Dispose();
    }
}
