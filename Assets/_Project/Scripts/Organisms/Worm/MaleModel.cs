using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The male: slimmer and shorter, with a tail of his own and the 93 neurons that go with it.
    internal sealed class MaleModel : WormModel, ISuitor, IMaleWormPose, IPairable
    {
        private readonly IMaleTail _tail;

        public MaleModel(IMaleTail tail, INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, ISurface surface,
            SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
            : base(network, probe, layout, items, surface, species, position, heading, seed)
        {
            _tail = tail;
            AddChannel(new NeuralChannel("Rays", "touch of a mate", NeuralChannelKind.Sensory, Cells(_tail.Rays)));
            AddChannel(new NeuralChannel("Hook and postcloacal", "HOA, HOB, PCA to PCC, the vulva", NeuralChannelKind.Sensory, Cells(_tail.Hook, _tail.Postcloacal)));
            AddChannel(new NeuralChannel("Spicule muscles", "protractors", NeuralChannelKind.Motor, Cells(_tail.Protractor)));
        }

        public float Spicules => _tail.Protraction;

        public IMate Partner => _tail.Partner;

        public override string Condition => _tail.Condition;

        public override float Girdle => 0.82f;

        public void Court(IMate nearest) => _tail.Court(nearest);

        // She is put alongside, with her neck at his tail.
        public (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate)
        {
            const float neck = 0.2f;
            const float aside = 0.06f;
            var last = Nodes.Count - 1;
            var axis = AxisAt(last);
            return (Nodes[last] + Vector3.Cross(Vector3.up, axis) * aside + axis * (neck * mate.BodyLength), axis);
        }

        protected override float ExtraReversal => _tail.Backing;

        // In his reconstruction the B-type neurons move the command balance a third as much per pA (0.009), and the
        // balance wavers two thirds as far. Scaled by that, he divides his time between forward and backward as she does.
        protected override float ForwardHoldCurrent => 1.2f;

        protected override float ForwardAgain => 0.006f;

        protected override float Stillness => _tail.Stillness;

        protected override void SenseMore(float dt)
        {
            _tail.Sense(Nodes[0], Nodes[Nodes.Count - 1], Radii[Nodes.Count - 2], dt);
            AddReading(new SensorReading("Scent of a mate", _tail.Scent * 100f, "%", _tail.Scent));
            AddReading(new SensorReading("Touch of a mate", _tail.Contact * 100f, "%", _tail.Contact));
            AddReading(new SensorReading("Answer to a mate", _tail.Readiness * 100f, "%", _tail.Readiness));
        }

        protected override void ActMore(float dt) => _tail.Act(dt);

        protected override void HoldBody(Vector3[] nodes, float dt) => _tail.Hold(nodes, Radii[nodes.Length - 2], dt);

        protected override string Describe(string behaviour) => _tail.Describe(behaviour);

        private static int[] Cells(params IReadOnlyList<int>[] groups)
        {
            var cells = new List<int>();
            foreach (var group in groups) cells.AddRange(group);
            return cells.ToArray();
        }
    }
}
