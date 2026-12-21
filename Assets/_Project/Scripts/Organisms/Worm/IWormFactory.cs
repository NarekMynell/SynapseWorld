using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Builds a worm of either sex around its nervous system: the body, and the model that senses and moves it.
    internal interface IWormFactory
    {
        IOrganismModel Hermaphrodite(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IWormPose pose);

        IOrganismModel Male(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IMaleWormPose pose);
    }
}
