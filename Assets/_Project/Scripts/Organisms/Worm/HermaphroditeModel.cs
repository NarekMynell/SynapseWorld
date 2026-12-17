using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The hermaphrodite: the shared body and nervous system, the vulva a male looks for, the cue on her cuticle he knows
    // her by and the ascarosides she leaves on the ground. Her own sperm makes her fertile without him; after a mating she
    // carries his as well.
    internal sealed class HermaphroditeModel : WormModel, IMate, IPairable
    {
        private const float Clearance = 0.02f;

        public HermaphroditeModel(INeuralNetwork network, IEnvironmentProbe probe, IPheromoneRelease pheromones, IHabitatLayout layout, IHabitatItems items,
            ISurface surface, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
            : base(network, probe, pheromones, layout, items, surface, species, position, heading, seed)
        {
        }

        public bool IsMated { get; private set; }

        public override float Girdle => 1f;

        public override float CuticleCue => 1f;

        public override string Condition => IsMated ? "mated, carries the sperm of a male" : "fertile by her own sperm";

        // A young adult gives off ascr#3, the most potent part of the blend that draws males, at about 2.2 fmol an hour
        // (55 fmol from 25 worm-hours; Kaplan et al. 2011).
        protected override float AscarosideRelease => 0.61f;

        // Her ASK answers less than his: in the laboratory strain the high activity of NPR-1 damps it (Macosko et al. 2009).
        protected override float AskShare => 0.3f;

        protected override float AdlShare => 1f;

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
