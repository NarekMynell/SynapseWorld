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
        private readonly IHabitatLayout _layout;
        private readonly IOrganismViewFactory _views;
        private readonly ISurface _surface;
        private readonly IWormFactory _worms;
        private readonly IFlyFactory _flies;

        public OrganismFactory(IEnvironmentProbe probe, IHabitatLayout layout, IOrganismViewFactory views, ISurface surface, IWormFactory worms, IFlyFactory flies)
        {
            _probe = probe;
            _layout = layout;
            _views = views;
            _surface = surface;
            _worms = worms;
            _flies = flies;
        }

        public ILivingOrganism Create(int id, int ordinal, SpeciesDefinition species, INeuralNetwork network, Vector3 position, Vector3? heading, bool newborn,
            Action<INeuralNetwork> release)
        {
            var seed = id * 7919 + 17;
            IOrganismModel model;
            IOrganismView view;
            switch (species.Kind)
            {
                case SpeciesKind.Nematode:
                    model = _worms.Hermaphrodite(network, species, position, heading, seed, newborn, out var worm);
                    view = _views.CreateWorm(worm);
                    break;
                case SpeciesKind.NematodeMale:
                    model = _worms.Male(network, species, position, heading, seed, newborn, out var male);
                    view = _views.CreateMaleWorm(male);
                    break;
                case SpeciesKind.Fly:
                    model = _flies.Create(FlySex.Female, network, species, position, heading, seed, out var fly);
                    view = _views.CreateFly(fly);
                    break;
                case SpeciesKind.FlyMale:
                    model = _flies.Create(FlySex.Male, network, species, position, heading, seed, out var maleFly);
                    view = _views.CreateMaleFly(maleFly);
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
