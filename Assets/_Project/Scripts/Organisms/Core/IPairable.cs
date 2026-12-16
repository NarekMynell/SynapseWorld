using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // An animal that another of the other sex can be set down beside.
    internal interface IPairable
    {
        (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate);
    }
}
