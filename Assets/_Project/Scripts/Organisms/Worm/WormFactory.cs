using System;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    internal sealed class WormFactory : IWormFactory
    {
        private readonly WormHabitat _habitat;

        public WormFactory(WormHabitat habitat) => _habitat = habitat;

        public IOrganismModel Hermaphrodite(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IWormPose pose)
        {
            var worm = new HermaphroditeModel(Flesh(network, species, 1f, position, heading, seed), network, _habitat, species, seed);
            pose = worm;
            return worm;
        }

        public IOrganismModel Male(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IMaleWormPose pose)
        {
            var male = new MaleModel(new MaleTail(network, species.SensoryGain), Flesh(network, species, WormAnatomy.MaleGirdle, position, heading, seed), network, _habitat, species, seed);
            pose = male;
            return male;
        }

        // The head is set down at the place given; which way the animal happens to point, and which flank it comes to
        // lie on, is placement only.
        private WormFlesh Flesh(INeuralNetwork network, SpeciesDefinition species, float girdle, Vector3 position, Vector3? heading, int seed)
        {
            var placement = new System.Random(seed);
            var angle = (float)(placement.NextDouble() * Math.PI * 2.0);
            var belly = placement.Next(2) == 0 ? 1f : -1f;
            var forward = heading ?? new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var body = new WormBody(species.BodyLength, WormAnatomy.Radii(girdle), position, forward);
            var ground = new WormGround(_habitat.Surface, _habitat.Layout, _habitat.Things, body, body);
            var motor = new WormMotor(network, new WormNeurons(network.Connectome), body, species.BodyLength, belly);
            return new WormFlesh(body, body, body, motor, ground, belly);
        }
    }
}
