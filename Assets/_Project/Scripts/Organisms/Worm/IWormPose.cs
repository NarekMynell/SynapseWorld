using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    public interface IWormPose
    {
        IReadOnlyList<Vector3> Nodes { get; }

        IReadOnlyList<float> Radii { get; }

        float PharynxActivity { get; }

        // Which flank the belly is on where the animal lies on its side: +1 to the left of the way to the tail, seen
        // from above, -1 to the right.
        float Belly { get; }

        // Eggs waiting in the uterus.
        int Eggs { get; }
    }
}
