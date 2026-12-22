using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // An animal that another of the other sex can be set down beside.
    internal interface IPairable
    {
        // Whether it is of an age to mate.
        bool Pairs { get; }

        // Where the mate would be set down and which way it would face: on one flank of this animal, or on the other.
        (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate, bool otherFlank);
    }
}
