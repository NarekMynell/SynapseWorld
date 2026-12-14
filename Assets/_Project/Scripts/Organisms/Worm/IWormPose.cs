using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    public interface IWormPose
    {
        IReadOnlyList<Vector3> Nodes { get; }

        IReadOnlyList<float> Radii { get; }

        float PharynxActivity { get; }
    }
}
