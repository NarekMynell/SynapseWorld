using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What another worm's tail meets of a body: where it lies, and what its cuticle carries.
    internal interface IWormBody
    {
        Vector3 Position { get; }

        IReadOnlyList<Vector3> Nodes { get; }

        IReadOnlyList<float> Radii { get; }

        float Length { get; }

        // How strongly the surface of the cuticle starts a male's contact response, 0..1. Adult hermaphrodites carry the
        // cue, males hardly; its molecules are not known (Weng et al. 2023).
        float CuticleCue { get; }
    }
}
