using System;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismFactory
    {
        // Full-grown, or newborn for the animals that are followed from the egg.
        ILivingOrganism Create(int id, int ordinal, SpeciesDefinition species, INeuralNetwork network, Vector3 position, Vector3? heading, bool newborn,
            Action<INeuralNetwork> release);
    }
}
