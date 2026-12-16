using System;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismFactory
    {
        ILivingOrganism Create(int id, int ordinal, SpeciesDefinition species, INeuralNetwork network, Vector3 position, Vector3? heading, Action<INeuralNetwork> release);
    }
}
