using UnityEngine;

namespace SynapseWorld.Organisms.Platynereis
{
    public interface IPlatynereisPose
    {
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        // Fraction of prototroch cells beating 0..1.
        float Ciliation { get; }

        // Parapodial chaetae spread 0..1 (startle).
        float Chaetae { get; }
    }
}
