using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // The weight of a loose thing: carried it is out of the world, let go it falls and lands.
    internal interface IRigidProp
    {
        // Picked up: out of the world until it is put down.
        void Hold();

        // Puts the held thing somewhere.
        void Place(Vector3 position, Quaternion rotation);

        // Put down: from here on gravity decides.
        void Release();
    }

    internal interface IRigidPropFactory
    {
        // Gives the object a rigid body. `moved` carries its drawing along when that is not on the object itself.
        IRigidProp Attach(GameObject owner, Action moved = null);
    }
}
