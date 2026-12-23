using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    public interface IFlyPose
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        IFlyAnatomy Anatomy { get; }

        IReadOnlyList<Vector3> Feet { get; }

        FlyBearing Bearing { get; }

        bool Flying { get; }

        // 0 folded under the head .. 1 extended onto the substrate.
        float Proboscis { get; }

        // 0..1, how fully the front legs are rubbing the antennae.
        float Grooming { get; }

        float Time { get; }
    }
}
