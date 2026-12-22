using UnityEngine;

namespace SynapseWorld.Habitat
{
    // The solid world as a body meets it. Everything drawn as solid answers here, whether it has a collider or is
    // small relief (grains, moss) kept in a height map, so no animal can pass through something the viewer sees.
    public interface ISurface
    {
        // First surface along a ray. Relief is added where the ray lands on ground from above; the water surface of
        // the pool counts when the animal is one that water carries.
        bool Cast(Vector3 origin, Vector3 direction, float distance, bool waterCarries, out SurfaceContact contact);

        // Height of the ground just under a point, relief included. The search starts `clearance` above the point, so
        // an animal under a leaf or a branch stays on the ground.
        float Ground(Vector3 point, float clearance);

        // Moves a sphere from one place toward another and stops it at the first solid it meets.
        bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 reached, out SurfaceContact contact);

        // Whether a sphere lies clear of everything solid.
        bool Clear(Vector3 centre, float radius);
    }
}
