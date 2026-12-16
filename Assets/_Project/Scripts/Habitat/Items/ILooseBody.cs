using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // A solid thing that lies in the tank by its own weight.
    internal interface ILooseBody
    {
        Rigidbody Body { get; }

        // Its solid shape: convex pieces, all on the body's own object.
        Collider[] Shape { get; }

        // Its density against that of seawater: below one it floats.
        float RelativeDensity { get; }

        // Puts the drawing where the body is, and with it whatever lies on it.
        void Draw();

        // A drop or a paste put on this thing goes where it goes.
        void Attach(Transform rider);

        void Detach(Transform rider);
    }
}
