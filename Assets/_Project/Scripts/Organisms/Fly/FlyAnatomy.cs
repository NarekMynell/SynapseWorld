using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Body plan of a female Drosophila in millimetres, thorax centre at the origin, +Z anterior, +Y dorsal, +X right
    // (proportions after the NeuroMechFly body model, Lobato-Rios et al. 2022). Legs: 0..2 left front to hind, 3..5 right.
    public static class FlyAnatomy
    {
        public const float FemurLength = 0.62f;
        public const float TibiaLength = 0.58f;
        public const float TarsusLength = 0.55f;

        public static Vector3 Hip(int leg)
        {
            var side = leg < 3 ? -1f : 1f;
            return (leg % 3) switch
            {
                0 => new Vector3(0.18f * side, -0.25f, 0.32f),
                1 => new Vector3(0.22f * side, -0.28f, 0.02f),
                _ => new Vector3(0.20f * side, -0.26f, -0.25f),
            };
        }

        // Resting foot placement relative to the thorax, on the substrate plane.
        public static Vector3 FootRest(int leg, float standHeight)
        {
            var side = leg < 3 ? -1f : 1f;
            return (leg % 3) switch
            {
                0 => new Vector3(0.62f * side, -standHeight, 1.05f),
                1 => new Vector3(1.05f * side, -standHeight, 0.05f),
                _ => new Vector3(0.85f * side, -standHeight, -1.0f),
            };
        }

        // Tripod gait: front and hind legs of one side swing with the middle leg of the other.
        public static float GaitOffset(int leg) => (leg == 0 || leg == 2 || leg == 4) ? 0f : 0.5f;
    }
}
