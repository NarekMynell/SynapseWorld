using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal interface IFlyFactory
    {
        // A fly of either sex with its feet and what belongs to its sex; the pose is the same animal for its view.
        IOrganismModel Create(FlySex sex, INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IFlyPose pose);
    }
}
