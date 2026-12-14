using UnityEngine;

namespace SynapseWorld.Organisms.Ciona
{
    public interface ICionaPose
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        // Tail bending, radians at the tip; positive to the left.
        float TailAngle { get; }
    }
}
