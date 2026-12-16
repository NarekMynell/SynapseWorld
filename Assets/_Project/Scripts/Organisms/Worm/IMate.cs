using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What a male meets of a hermaphrodite: her body, and the vulva at the middle of it.
    internal interface IMate
    {
        IReadOnlyList<Vector3> Nodes { get; }

        IReadOnlyList<float> Radii { get; }

        float Length { get; }

        bool IsMated { get; }

        void Inseminate();
    }
}
