using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Spectral irradiance at a point in four bands, W/m^2, and the direction light arrives from (unit, toward source).
    public readonly struct LightSample
    {
        public LightSample(float ultraviolet, float blue, float green, float red, Vector3 direction)
        {
            Ultraviolet = ultraviolet;
            Blue = blue;
            Green = green;
            Red = red;
            Direction = direction;
        }

        public float Ultraviolet { get; }

        public float Blue { get; }

        public float Green { get; }

        public float Red { get; }

        public Vector3 Direction { get; }

        public float Total => Ultraviolet + Blue + Green + Red;

        // Effective drive for a photopigment with the given relative band sensitivities.
        public float Weighted(float uv, float blue, float green, float red) => Ultraviolet * uv + Blue * blue + Green * green + Red * red;
    }
}
