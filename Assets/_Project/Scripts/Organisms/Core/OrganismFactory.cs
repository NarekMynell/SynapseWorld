using System;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Platynereis;
using SynapseWorld.Organisms.Worm;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismFactory : IOrganismFactory
    {
        private readonly IEnvironmentProbe _probe;
        private readonly IPheromoneRelease _pheromones;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly IOrganismViewFactory _views;
        private readonly ISurface _surface;

        public OrganismFactory(IEnvironmentProbe probe, IPheromoneRelease pheromones, IHabitatLayout layout, IHabitatItems items, IOrganismViewFactory views, ISurface surface)
        {
            _probe = probe;
            _pheromones = pheromones;
            _layout = layout;
            _items = items;
            _views = views;
            _surface = surface;
        }

        public ILivingOrganism Create(int id, int ordinal, SpeciesDefinition species, INeuralNetwork network, Vector3 position, Vector3? heading, Action<INeuralNetwork> release)
        {
            var seed = id * 7919 + 17;
            IOrganismModel model;
            IOrganismView view;
            switch (species.Kind)
            {
                case SpeciesKind.Nematode:
                    var worm = new HermaphroditeModel(network, _probe, _pheromones, _layout, _items, _surface, species, position, heading, seed);
                    model = worm;
                    view = _views.CreateWorm(worm);
                    break;
                case SpeciesKind.NematodeMale:
                    var male = new MaleModel(new MaleTail(network, species.SensoryGain), network, _probe, _pheromones, _layout, _items, _surface, species, position, heading, seed);
                    model = male;
                    view = _views.CreateMaleWorm(male);
                    break;
                case SpeciesKind.Fly:
                    var fly = new FlyModel(network, _probe, _layout, _items, _surface, species, position, heading, seed);
                    model = fly;
                    view = _views.CreateFly(fly);
                    break;
                case SpeciesKind.Ascidian:
                    var ciona = new CionaModel(network, _probe, _layout, _surface, species, position, seed);
                    model = ciona;
                    view = _views.CreateCiona(ciona);
                    break;
                case SpeciesKind.Annelid:
                    var larva = new PlatynereisModel(network, _probe, _layout, _surface, species, position, seed);
                    model = larva;
                    view = _views.CreatePlatynereis(larva);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(species), species.Kind, "Unknown species kind.");
            }

            return new Organism(id, species, ordinal, network, model, view, release);
        }
    }
}
