using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // A hermaphrodite as a male meets her: a body with a vulva on its belly.
    internal interface IMate : IWormBody
    {
        bool IsMated { get; }

        // A larva has no vulva yet.
        bool HasVulva { get; }

        // Where the vulva opens on her surface, which way it faces, and the node of her body just ahead of it.
        void VulvaAt(out Vector3 opening, out Vector3 outward, out int node);

        void Inseminate();
    }
}
