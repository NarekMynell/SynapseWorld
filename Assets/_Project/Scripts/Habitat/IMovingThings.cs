using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Loose things that are falling, sliding or rolling right now. Empty almost all the time.
    public interface IMovingThings
    {
        IReadOnlyList<Collider> Colliders { get; }

        // Millimetres per second.
        Vector3 VelocityOf(Collider collider);
    }
}
