using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The body of a fly of a given size, mm, about the centre of its thorax.
    public interface IFlyAnatomy
    {
        // The length of the body as a share of that of the measured female.
        float Size { get; }

        // Half the width of thorax and abdomen.
        float BodyGirth { get; }

        // Thorax centre above the substrate in the standing posture.
        float StandHeight { get; }

        // The middle of the brain, between the eyes.
        Vector3 BrainOffset { get; }

        // The end of the abdomen.
        Vector3 Tail { get; }

        // An antenna, at the front of the head: -1 the left one, 1 the right one.
        Vector3 Antenna(float side);

        // Tip of the proboscis at an extension from 0, folded under the head, to 1.
        Vector3 Labellum(float extension);
    }
}
