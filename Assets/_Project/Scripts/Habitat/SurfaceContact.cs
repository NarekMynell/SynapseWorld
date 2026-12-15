using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Where a body met the world: the point, the surface normal there, and what it met.
    public readonly struct SurfaceContact
    {
        public SurfaceContact(Vector3 point, Vector3 normal, SurfaceMedium medium, Collider collider)
        {
            Point = point;
            Normal = normal;
            Medium = medium;
            Collider = collider;
        }

        public Vector3 Point { get; }

        public Vector3 Normal { get; }

        public SurfaceMedium Medium { get; }

        // Null for water and for small relief.
        public Collider Collider { get; }
    }
}
