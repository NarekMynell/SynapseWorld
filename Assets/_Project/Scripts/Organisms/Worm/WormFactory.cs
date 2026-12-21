using System;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    internal sealed class WormFactory : IWormFactory
    {
        private readonly WormHabitat _habitat;

        public WormFactory(IEnvironmentProbe probe, IPheromoneRelease pheromones, IHabitatLayout layout, IHabitatItems items, ISurface surface, IMovingThings things)
        {
            _habitat = new WormHabitat(probe, pheromones, layout, items, surface, things);
        }

        public IOrganismModel Hermaphrodite(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IWormPose pose)
        {
            var worm = new HermaphroditeModel(Flesh(species, 1f, position, heading, seed), network, _habitat, species, seed);
            pose = worm;
            return worm;
        }

        public IOrganismModel Male(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IMaleWormPose pose)
        {
            var male = new MaleModel(new MaleTail(network, species.SensoryGain), Flesh(species, WormAnatomy.MaleGirdle, position, heading, seed), network, _habitat, species, seed);
            pose = male;
            return male;
        }

        // The head is set down at the place given; which way the animal happens to point is placement only.
        private static WormFlesh Flesh(SpeciesDefinition species, float girdle, Vector3 position, Vector3? heading, int seed)
        {
            var angle = (float)(new System.Random(seed).NextDouble() * Math.PI * 2.0);
            var forward = heading ?? new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var body = new WormBody(species.BodyLength, WormAnatomy.Radii(girdle), position, forward);
            return new WormFlesh(body, body, body);
        }
    }
}
