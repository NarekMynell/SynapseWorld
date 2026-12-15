namespace SynapseWorld.Core.Mathematics
{
    public static class Curves
    {
        // Hermite step that is 0 below edge0 and 1 above edge1, as smoothstep in shading languages.
        // (UnityEngine.Mathf.SmoothStep interpolates between two values instead.)
        public static float Smoothstep(float edge0, float edge1, float x)
        {
            var t = (x - edge0) / (edge1 - edge0);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }
    }
}
