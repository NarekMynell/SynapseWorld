using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    public interface IFlyPose
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        IReadOnlyList<Vector3> Feet { get; }

        bool Flying { get; }

        float Proboscis { get; }

        float Grooming { get; }

        float Time { get; }
    }
}
