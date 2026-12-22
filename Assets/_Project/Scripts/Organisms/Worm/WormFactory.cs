using System;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    internal sealed class WormFactory : IWormFactory
    {
        // The ways a worm set down may point that are tried for one along which its whole length lies free, the places
        // along the body that are looked at, how far over the ground and how wide, mm, and the step in the ground
        // between two of them that counts as a stone or a bank across the body.
        private const int Headings = 12;
        private const int LieChecks = 16;
        private const float LieLift = 0.07f;
        private const float LieGirth = 0.03f;
        private const float LieStep = 0.15f;
        // Where no way is free, among stems that stand closer than a worm is long, how far around a free place is
        // looked for, mm, in rings this far apart.
        private const float LieReach = 4f;
        private const float LieRing = 0.5f;
        // What AIA and AIY have over AIB in a worm that crawls off food with nothing to smell, and the weight with which
        // the three lean on its command balance: in his reconstruction they waver twice as far as in hers.
        private const float HerSearchRest = -0.016f;
        private const float HerSearchWeight = 0.25f;
        private const float HisSearchRest = 0f;
        private const float HisSearchWeight = 0.12f;

        private readonly WormHabitat _habitat;

        public WormFactory(WormHabitat habitat) => _habitat = habitat;

        public IOrganismModel Hermaphrodite(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, bool newborn, out IWormPose pose)
        {
            var cells = new WormNeurons(network.Connectome);
            var command = new WormCommand(network, cells, HerSearchRest, HerSearchWeight);
            var worm = new HermaphroditeModel(Flesh(network, cells, command, species, 1f, position, heading, seed, newborn), network, _habitat, species, seed);
            pose = worm;
            return worm;
        }

        public IOrganismModel Male(INeuralNetwork network, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed, bool newborn, out IMaleWormPose pose)
        {
            var cells = new WormNeurons(network.Connectome);
            var command = new WormCommand(network, cells, HisSearchRest, HisSearchWeight);
            var flesh = Flesh(network, cells, command, species, WormAnatomy.MaleGirdle, position, heading, seed, newborn);
            var male = new MaleModel(new MaleTail(network, species.SensoryGain), flesh, network, _habitat, species, seed);
            pose = male;
            return male;
        }

        // The head is set down at the place given or, where the body would not lie free there, as near to it as it does;
        // which way the animal happens to point, and which flank it comes to lie on, is placement only.
        private WormFlesh Flesh(INeuralNetwork network, WormNeurons cells, IWormCommand command, SpeciesDefinition species, float girdle, Vector3 position, Vector3? heading,
            int seed, bool newborn)
        {
            var placement = new System.Random(seed);
            var angle = (float)(placement.NextDouble() * Math.PI * 2.0);
            var belly = placement.Next(2) == 0 ? 1f : -1f;
            var hours = newborn ? 0f : WormLife.Grown;
            var share = WormLife.Length(hours);
            var length = species.BodyLength * share;
            var forward = heading ?? FreeLie(ref position, angle, length);
            var body = new WormBody(length, WormAnatomy.Radii(girdle * WormLife.Girth(share)), position, forward);
            var ground = new WormGround(_habitat.Surface, _habitat.Layout, _habitat.Things, body, body);
            var motor = new WormMotor(network, cells, body, belly);
            return new WormFlesh(body, body, body, command, motor, ground, new LarvalLife(body, species.BodyLength, girdle, hours), belly);
        }

        // A worm is not set down across a stem or a stone, where the half of it that lies beyond could never follow:
        // of the ways it could point, the first from the one drawn along which nothing stands.
        private Vector3 FreeLie(ref Vector3 head, float angle, float length)
        {
            var surface = _habitat.Surface;
            for (var ring = 0f; ring <= LieReach; ring += LieRing)
            {
                var places = ring > 0f ? Headings : 1;
                for (var place = 0; place < places; place++)
                {
                    var around = angle + place * Mathf.PI * 2f / Headings;
                    var from = head + new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around)) * ring;
                    from.y = surface.Ground(from + Vector3.up * 2f, 4f);
                    if (ring > 0f && Mathf.Abs(from.y - head.y) > ring) continue;
                    for (var turn = 0; turn < Headings; turn++)
                    {
                        var a = angle + turn * Mathf.PI * 2f / Headings;
                        var forward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        if (!LiesFree(from, forward, length)) continue;
                        head = from;
                        return forward;
                    }
                }
            }

            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private bool LiesFree(Vector3 head, Vector3 forward, float length)
        {
            var surface = _habitat.Surface;
            var before = 0f;
            for (var i = 0; i <= LieChecks; i++)
            {
                var point = head - forward * (length * i / LieChecks);
                var ground = surface.Ground(point + Vector3.up * 2f, 4f);
                if (i > 0 && Mathf.Abs(ground - before) > LieStep) return false;
                before = ground;
                point.y = ground + LieLift;
                if (!surface.Clear(point, LieGirth)) return false;
            }

            return true;
        }
    }
}
