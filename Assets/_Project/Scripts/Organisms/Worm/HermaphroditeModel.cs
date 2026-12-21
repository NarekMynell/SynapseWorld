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

        public HermaphroditeModel(WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
            : base(flesh, network, habitat, species, seed)
        {
        }

        public bool IsMated { get; private set; }

        public override float CuticleCue => 1f;

        public override string Condition => IsMated ? "mated, carries the sperm of a male" : "fertile by her own sperm";

        // A young adult gives off ascr#3, the most potent part of the blend that draws males, at about 2.2 fmol an hour
        // (55 fmol from 25 worm-hours; Kaplan et al. 2011).
        protected override float AscarosideRelease => 0.61f;

        // Her ASK answers less than his: in the laboratory strain the high activity of NPR-1 damps it (Macosko et al. 2009).
        protected override float AskShare => 0.3f;

        protected override float AdlShare => 1f;

        public void Inseminate() => IsMated = true;

        public void VulvaAt(out Vector3 opening, out Vector3 outward, out int node)
        {
            var frame = Frame;
            var at = WormAnatomy.Vulva * WormAnatomy.Segments;
            node = Mathf.Min((int)at, WormAnatomy.Segments - 1);
            var along = at - node;
            var centre = Vector3.Lerp(frame.Nodes[node], frame.Nodes[node + 1], along);
            var way = frame.Nodes[node + 1] - frame.Nodes[node];
            // The belly is to the left of the way to the tail when Belly is positive.
            outward = new Vector3(-way.z, 0f, way.x).normalized * Belly;
            opening = centre + outward * Mathf.Lerp(frame.Radii[node], frame.Radii[node + 1], along);
        }

        // He is put alongside, as in a mating assay, with his tail on her neck.
        public (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate)
        {
            const int neck = WormAnatomy.Segments / 5;
            var axis = Posture.AxisAt(neck);
            var frame = Frame;
            var tail = frame.Nodes[neck] + Vector3.Cross(Vector3.up, axis) * (frame.Radii[neck] + Clearance);
            return (tail + axis * mate.BodyLength, axis);
        }
    }
}
