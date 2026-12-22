using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Body plan of an adult Drosophila in millimetres, thorax centre at the origin, +Z anterior, +Y dorsal, +X right.
    // Segment lengths and joints are those of the micro-CT scanned female of NeuroMechFly (Lobato-Rios et al. 2022).
    // Legs: 0..2 left front to hind, 3..5 right.
    public static class FlyAnatomy
    {
        private static readonly float[] Coxae = { 0.365f, 0.181f, 0.199f };
        private static readonly float[] Femurs = { 0.705f, 0.784f, 0.836f };
        private static readonly float[] Tibiae = { 0.518f, 0.667f, 0.684f };
        private static readonly float[] Tarsi = { 0.674f, 0.715f, 0.8f };

        // Coxa, femur, tibia and tarsus of each leg.
        public const int LegSegments = 4 * 6;

        // Half the width of thorax and abdomen, mm.
        public const float BodyGirth = 0.5f;

        // Thorax centre above the substrate in the standing posture.
        public const float StandHeight = 0.92f;

        // From the scan's own origin, at the neck, to the thorax centre.
        public static Vector3 ScanOrigin => new Vector3(0f, 0.05f, 0.47f);

        public static Vector3 Neck => ScanOrigin + new Vector3(0f, 0.0007f, 0.0287f);

        // The middle of the brain, between the eyes.
        public static Vector3 BrainOffset => Neck + new Vector3(0f, 0.06f, 0.2f);

        // Antennae, at the front of the head.
        public static Vector3 Antenna(float side) => Neck + new Vector3(0.1f * side, 0.05f, 0.5f);

        // Tip of the proboscis: folded under the head, or extended down to the substrate.
        public static Vector3 Labellum(float extension) => new Vector3(0f, Mathf.Lerp(-0.26f, -StandHeight + 0.02f, extension), Mathf.Lerp(0.88f, 0.98f, extension));

        public static float Coxa(int leg) => Coxae[leg % 3];

        public static float Femur(int leg) => Femurs[leg % 3];

        public static float Tibia(int leg) => Tibiae[leg % 3];

        public static float Tarsus(int leg) => Tarsi[leg % 3];

        // How far from its hip a foot can stand without the leg being stretched straight.
        public static float Reach(int leg) => Coxa(leg) + 0.9f * (Femur(leg) + Tibia(leg)) + 0.6f * Tarsus(leg);

        public static Vector3 Hip(int leg)
        {
            var side = leg < 3 ? -1f : 1f;
            return ScanOrigin + (leg % 3) switch
            {
                0 => new Vector3(0.172f * side, -0.23f, -0.161f),
                1 => new Vector3(0.125f * side, -0.482f, -0.557f),
                _ => new Vector3(0.087f * side, -0.497f, -0.784f),
            };
        }

        // Resting foot placement relative to the thorax, on the substrate plane.
        public static Vector3 FootRest(int leg)
        {
            var side = leg < 3 ? -1f : 1f;
            return (leg % 3) switch
            {
                0 => new Vector3(0.82f * side, -StandHeight, 1.22f),
                1 => new Vector3(1.36f * side, -StandHeight, 0.02f),
                _ => new Vector3(1.02f * side, -StandHeight, -1.36f),
            };
        }

        // Tripod gait: front and hind legs of one side swing with the middle leg of the other.
        public static float GaitOffset(int leg) => (leg == 0 || leg == 2 || leg == 4) ? 0f : 0.5f;
    }
}
