using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal sealed class FlyFactory : IFlyFactory
    {
        // A male is nine tenths of a female's length of thorax, and no two flies are the same size: 3 % either way.
        private const float MaleSize = 0.9f;
        private const float SizeSpread = 0.03f;

        private readonly IEnvironmentProbe _probe;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly ISurface _surface;
        private readonly IFlyCompany _company;
        private readonly IFlyEggGround _eggs;

        public FlyFactory(IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, ISurface surface, IFlyCompany company, IFlyEggGround eggs)
        {
            _probe = probe;
            _layout = layout;
            _items = items;
            _surface = surface;
            _company = company;
            _eggs = eggs;
        }

        public IOrganismModel Create(FlySex sex, INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, out IFlyPose pose)
        {
            var size = (sex == FlySex.Male ? MaleSize : 1f) * (1f + SizeSpread * (2f * (float)new System.Random(seed ^ 0x5F3759DF).NextDouble() - 1f));
            var anatomy = new FlyAnatomy(size, sex == FlySex.Male);
            IFlyCourtship courtship = sex == FlySex.Male
                ? new MaleCourtship(network, _company, seed)
                : new FemaleMating(network, _company, _probe, _eggs, seed);
            var fly = new FlyModel(network, _probe, _layout, _items, _surface, new FlyFeet(_surface, anatomy), anatomy, courtship, species, position, heading, seed);
            courtship.Bind(fly, fly);
            pose = fly;
            return fly;
        }
    }
}
