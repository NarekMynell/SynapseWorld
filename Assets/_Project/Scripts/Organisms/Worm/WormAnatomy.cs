using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Proportions of the adult worm that both the body and its muscles are built to.
    internal static class WormAnatomy
    {
        // Joints along the body, and the rows of body-wall muscle in each of its four quadrants.
        public const int Segments = 32;
        public const int Nodes = Segments + 1;
        public const int MuscleRows = 24;
        // Half the width of an adult hermaphrodite at mid-body, mm.
        public const float BodyRadius = 0.04f;
        // The male is slimmer.
        public const float MaleGirdle = 0.82f;
        // The vulva opens on the belly at the middle of the body.
        public const float Vulva = 0.5f;

        // The head narrows over a quarter of the length to lips a third as wide as the body, which is widest at its
        // middle; the tail is drawn out to a spike (outline after light micrographs of the adult hermaphrodite).
        public static float[] Radii(float girdle)
        {
            var radii = new float[Nodes];
            Shape(radii, girdle);
            return radii;
        }

        // The same outline at another girth, written into radii that are in use.
        public static void Shape(float[] radii, float girdle)
        {
            for (var i = 0; i < Nodes; i++)
            {
                var s = (float)i / Segments;
                var nose = Mathf.Lerp(0.3f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(s / 0.25f), 1.5f));
                var tail = s > 0.72f ? Mathf.Pow(1f - (s - 0.72f) / 0.28f, 1.3f) * 0.94f + 0.06f : 1f;
                radii[i] = BodyRadius * girdle * nose * tail * (1f + 0.08f * Mathf.Sin(Mathf.PI * s));
            }
        }
    }
}
