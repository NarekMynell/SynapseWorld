using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The hermaphrodite: the shared body and nervous system, and the vulva a male looks for. Her own sperm makes her
    // fertile without him; after a mating she carries his as well.
    internal sealed class HermaphroditeModel : WormModel, IMate, IPairable
    {
        public HermaphroditeModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, ISurface surface,
            SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
            : base(network, probe, layout, items, surface, species, position, heading, seed)
        {
        }

        private const float Clearance = 0.02f;

        public bool IsMated { get; private set; }

        public override float Girdle => 1f;

        public override string Condition => IsMated ? "mated, carries the sperm of a male" : "fertile by her own sperm";

        public void Inseminate() => IsMated = true;

        // He is put alongside, as in a mating assay, with his tail on her neck.
        public (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate)
        {
            const int neck = 5;
            var axis = AxisAt(neck);
            var tail = Nodes[neck] + Vector3.Cross(Vector3.up, axis) * (Radii[neck] + Clearance);
            return (tail + axis * mate.BodyLength, axis);
        }
    }
}
