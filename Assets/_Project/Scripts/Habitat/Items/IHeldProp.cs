using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // What the hand needs of a thing it holds.
    internal interface IHeldProp : IHabitatProp
    {
        Transform Root { get; }

        // Null for drops, pastes and films, which have no shape of their own and lie where they are put.
        ILooseBody Loose { get; }

        // Lays a thing without a body on a surface.
        void Lay(Vector3 point, Vector3 normal);
    }
}
