using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface ILooseBodyFactory
    {
        // Gives weight to an object that already has its colliders. Density in milligrams per cubic millimetre, volume in
        // cubic millimetres.
        ILooseBody Create(GameObject owner, float density, float volume, Action draw = null);
    }
}
