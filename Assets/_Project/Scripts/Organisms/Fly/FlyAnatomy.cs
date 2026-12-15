using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Body plan of a female Drosophila in millimetres, thorax centre at the origin, +Z anterior, +Y dorsal, +X right
    // (proportions after the NeuroMechFly body model, Lobato-Rios et al. 2022). Legs: 0..2 left front to hind, 3..5 right.
    public static class FlyAnatomy
    {
        public const float CoxaLength = 0.30f;
        public const float FemurLength = 0.66f;
        public const float TibiaLength = 0.62f;
        public const float TarsusLength = 0.58f;

        // Half the width of thorax and abdomen, mm.
        public const float BodyGirth = 0.5f;

        // Thorax centre above the substrate in the standing posture.
        public const float StandHeight = 0.85f;

        // The brain sits in the head, about a millimetre ahead of the thorax centre.
        public static Vector3 BrainOffset => new Vector3(0f, 0.16f, 0.98f);

        // Antennae, at the front of the head.
        public static Vector3 Antenna(float side) => new Vector3(0.11f * side, 0.2f, 1.28f);

        // Tip of the proboscis: folded under the head, or extended down to the substrate.
        public static Vector3 Labellum(float extension) => new Vector3(0f, Mathf.Lerp(-0.2f, -StandHeight + 0.02f, extension), Mathf.Lerp(1.05f, 1.2f, extension));

        public static Vector3 Hip(int leg)
        {
            var side = leg < 3 ? -1f : 1f;
            return (leg % 3) switch
            {
                0 => new Vector3(0.17f * side, -0.30f, 0.36f),
                1 => new Vector3(0.21f * side, -0.34f, 0.06f),
                _ => new Vector3(0.19f * side, -0.32f, -0.22f),
            };
        }

        // Resting foot placement relative to the thorax, on the substrate plane.
        public static Vector3 FootRest(int leg)
        {
            var side = leg < 3 ? -1f : 1f;
            return (leg % 3) switch
            {
                0 => new Vector3(0.78f * side, -StandHeight, 1.15f),
                1 => new Vector3(1.25f * side, -StandHeight, 0.12f),
                _ => new Vector3(0.95f * side, -StandHeight, -1.1f),
            };
        }

        // Tripod gait: front and hind legs of one side swing with the middle leg of the other.
        public static float GaitOffset(int leg) => (leg == 0 || leg == 2 || leg == 4) ? 0f : 0.5f;
    }
}
