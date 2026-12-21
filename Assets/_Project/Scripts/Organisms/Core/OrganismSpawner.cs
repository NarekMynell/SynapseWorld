using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Messages;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismSpawner : IOrganismSpawner, IOrganismRegistry, IOrganismPopulation, IDisposable
    {
        // Exact or exponential integration keeps these steps accurate for time constants of 5 ms (synapses) and above.
        // The graded network is stepped exactly for inputs that hold over a step; its slow parts, synaptic release and
        // channel noise, change over tenths of a second.
        private const float GradedStep = 0.005f;
        private const float SpikingStep = 0.001f;
        // Rate of background synaptic events of either sign in the whole-brain model; their size is the species' noise.
        private const float FlyNoiseHertz = 250f;
        // Decay of spike-frequency adaptation, the after-hyperpolarisation that builds up while a cell keeps firing.
        private const float AdaptationSeconds = 0.3f;

        private readonly OrganismsConfig _config;
        private readonly IConnectomeLibrary _connectomes;
        private readonly INeuralNetworkFactory _networks;
        private readonly IOrganismFactory _factory;
        private readonly IHabitatLayout _layout;
        private readonly IPublisher<OrganismAdded> _added;
        private readonly IPublisher<OrganismRemoved> _removed;
        private readonly List<ILivingOrganism> _members = new List<ILivingOrganism>();
        private readonly List<IOrganism> _public = new List<IOrganism>();
        private readonly Dictionary<Collider, ILivingOrganism> _byCollider = new Dictionary<Collider, ILivingOrganism>();
        private readonly Dictionary<SpeciesDefinition, int> _ordinals = new Dictionary<SpeciesDefinition, int>();
        private readonly int _groundMask;
        private int _nextId = 1;

        public OrganismSpawner(OrganismsConfig config, IConnectomeLibrary connectomes, INeuralNetworkFactory networks, IOrganismFactory factory,
            IHabitatLayout layout, IPublisher<OrganismAdded> added, IPublisher<OrganismRemoved> removed)
        {
            _config = config;
            _connectomes = connectomes;
            _networks = networks;
            _factory = factory;
            _layout = layout;
            _added = added;
            _removed = removed;
            _groundMask = LayerMask.GetMask(HabitatLayers.Habitat);
        }

        public IReadOnlyList<SpeciesDefinition> Species => _config.Species;

        public IReadOnlyList<IOrganism> Organisms => _public;

        public IReadOnlyList<ILivingOrganism> Members => _members;

        public int Count(SpeciesDefinition species)
        {
            var count = 0;
            foreach (var m in _members) if (m.Species == species) count++;
            return count;
        }

        public bool TryFind(Collider collider, out IOrganism organism)
        {
            var found = _byCollider.TryGetValue(collider, out var member);
            organism = member;
            return found;
        }

        public bool TryPlace(SpeciesDefinition species, Vector3 point, out Vector3 placed)
        {
            placed = point;
            var bounds = _layout.Interior;
            if (point.x < bounds.min.x + 1f || point.x > bounds.max.x - 1f || point.z < bounds.min.z + 1f || point.z > bounds.max.z - 1f) return false;
            var inPool = _layout.IsInPool(point.x, point.z);
            if (species.Habitat == HabitatNeed.Seawater)
            {
                if (!inPool) return false;
                var floor = _layout.GroundHeight(point.x, point.z);
                placed = new Vector3(point.x, Mathf.Clamp(Mathf.Min(point.y, _layout.WaterLevel - 2.5f), floor + 1f, _layout.WaterLevel - 0.5f), point.z);
                return _layout.WaterLevel - floor > 2f;
            }

            if (inPool) return false;
            if (Physics.Raycast(point + Vector3.up * 30f, Vector3.down, out var hit, 80f, _groundMask, QueryTriggerInteraction.Ignore)) placed = hit.point;
            else placed = new Vector3(point.x, _layout.GroundHeight(point.x, point.z), point.z);
            return true;
        }

        public bool TryPlaceBeside(SpeciesDefinition species, Vector3 point, out Vector3 placed)
        {
            const float above = 1.2f;
            const float level = 0.5f;
            placed = point;
            if (species.Habitat == HabitatNeed.Seawater) return TryPlace(species, point, out placed);
            var bounds = _layout.Interior;
            if (point.x < bounds.min.x + 1f || point.x > bounds.max.x - 1f || point.z < bounds.min.z + 1f || point.z > bounds.max.z - 1f) return false;
            if (_layout.IsInPool(point.x, point.z)) return false;
            if (!Physics.Raycast(point + Vector3.up * above, Vector3.down, out var hit, above + level, _groundMask, QueryTriggerInteraction.Ignore)) return false;
            placed = hit.point;
            return Mathf.Abs(hit.point.y - point.y) <= level;
        }

        public async UniTask<IOrganism> SpawnAsync(SpeciesDefinition species, Vector3 position, Vector3? heading, IProgress<float> progress, CancellationToken cancellationToken)
        {
            if (Count(species) >= species.MaxCount) throw new InvalidOperationException($"At most {species.MaxCount} {species.CommonName} at once.");
            var connectome = await _connectomes.LoadAsync(species.ConnectomeFile, progress, cancellationToken);
            var id = _nextId++;
            var network = CreateNetwork(species, connectome, id);
            _ordinals.TryGetValue(species, out var ordinal);
            _ordinals[species] = ++ordinal;
            var organism = _factory.Create(id, ordinal, species, network, position, heading, ReleaseNetwork);
            _members.Add(organism);
            _public.Add(organism);
            if (organism.View.Collider != null) _byCollider[organism.View.Collider] = organism;
            _added.Publish(new OrganismAdded(organism));
            return organism;
        }

        public void Despawn(IOrganism organism)
        {
            if (!(organism is ILivingOrganism member) || !_members.Remove(member)) return;
            _public.Remove(member);
            if (member.View.Collider != null) _byCollider.Remove(member.View.Collider);
            _removed.Publish(new OrganismRemoved(member));
            member.Dispose();
        }

        public void Dispose()
        {
            foreach (var m in _members) m.Dispose();
            _members.Clear();
            _public.Clear();
            _byCollider.Clear();
        }

        private INeuralNetwork CreateNetwork(SpeciesDefinition species, IConnectome connectome, int id)
        {
            switch (species.Kind)
            {
                case SpeciesKind.Nematode:
                case SpeciesKind.NematodeMale:
                    return _networks.CreateGraded(connectome, new GradedNetworkSettings { TimeStep = GradedStep, NoiseCurrent = species.NeuralNoise, Seed = (uint)id });
                case SpeciesKind.Fly:
                    var shiu = new SpikingNetworkSettings
                    {
                        BackgroundRate = FlyNoiseHertz,
                        BackgroundWeight = species.NeuralNoise,
                        AdaptationIncrement = species.Adaptation,
                        AdaptationTimeConstant = AdaptationSeconds,
                    };
                    if (_networks.TryCreateGpuSpiking(connectome, shiu, out var gpu)) return gpu;
                    throw new NotSupportedException("The whole-brain fly model needs WebGPU compute shaders, which this browser or device does not provide.");
                default:
                    return _networks.CreateSpiking(connectome, new SpikingNetworkSettings
                    {
                        TimeStep = SpikingStep,
                        WeightPerUnit = species.WeightPerUnit,
                        BackgroundRate = species.NeuralNoise,
                        BackgroundWeight = 3f,
                        AdaptationIncrement = species.Adaptation,
                        AdaptationTimeConstant = AdaptationSeconds,
                        Seed = (uint)id,
                    });
            }
        }

        private void ReleaseNetwork(INeuralNetwork network) => _networks.Release(network);
    }
}
