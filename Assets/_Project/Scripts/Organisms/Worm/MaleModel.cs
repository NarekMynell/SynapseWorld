using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;
using Random = System.Random;

namespace SynapseWorld.Organisms.Worm
{
    // The male: slimmer and shorter, with a tail of his own and the 93 neurons that go with it. He finds hermaphrodites
    // by what they leave on the ground and knows one by the touch of her cuticle; nothing tells him which worm she is.
    internal sealed class MaleModel : WormModel, ISuitor, IMaleWormPose, IPairable
    {
        // Ascr#3 draws males from 1 pM (Srinivasan et al. 2008), nM; receptor adaptation, s.
        private const float CemFloor = 0.001f;
        private const float CemAdaptSeconds = 5f;
        // Within one male about two CEM responses in three are a rise in calcium and the rest a fall, whichever of the
        // four cells it is (Narayan et al. 2016).
        private const double ExcitedShare = 2.0 / 3.0;

        private readonly IMaleTail _tail;
        private readonly INeuralNetwork _network;
        private readonly float _gain;
        private readonly int[] _cem;
        private readonly bool[] _cemExcited;
        private SensoryFilter _cemFilter;

        public MaleModel(IMaleTail tail, INeuralNetwork network, IEnvironmentProbe probe, IPheromoneRelease pheromones, IHabitatLayout layout, IHabitatItems items,
            ISurface surface, SpeciesDefinition species, Vector3 position, Vector3? heading, int seed)
            : base(network, probe, pheromones, layout, items, surface, species, position, heading, seed)
        {
            _tail = tail;
            _network = network;
            _gain = species.SensoryGain;
            _cem = CellGroups.OrEmpty(network.Connectome, "mate.scent");
            _cemExcited = new bool[_cem.Length];
            var draw = new Random(seed * 7919 + 17);
            for (var i = 0; i < _cem.Length; i++) _cemExcited[i] = draw.NextDouble() < ExcitedShare;
            AddChannel(new NeuralChannel("CEM", "ascarosides, male only", NeuralChannelKind.Sensory, _cem));
            AddChannel(new NeuralChannel("Rays", "touch of a body at the fan", NeuralChannelKind.Sensory, Cells(_tail.Rays)));
            AddChannel(new NeuralChannel("Hook and postcloacal", "HOA, HOB, PCA to PCC, the vulva", NeuralChannelKind.Sensory, Cells(_tail.Hook, _tail.Postcloacal)));
            AddChannel(new NeuralChannel("Spicule muscles", "protractors", NeuralChannelKind.Motor, Cells(_tail.Protractor)));
        }

        public float Spicules => _tail.Protraction;

        public IMate Partner => _tail.Partner;

        public override string Condition => _tail.Condition;

        public override float Girdle => 0.82f;

        // Males hold other males only a little (Weng et al. 2023).
        public override float CuticleCue => 0.1f;

        // He gives off mostly ascr#10 instead of ascr#3 (Izrayelit et al. 2012), which is not modelled.
        protected override float AscarosideRelease => 0f;

        protected override float AskShare => 1f;

        // In males ADL answers ascr#3 less (Jang et al. 2012).
        protected override float AdlShare => 0.3f;

        public void Meet(IReadOnlyList<IWormBody> worms) => _tail.Meet(worms, this);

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
            // The CEMs of the head answer ascarosides, each by a rise or by a fall of its own; after a mating his interest
            // comes back as his answer to touch does.
            var change = _cemFilter.LogContrast(Ascaroside, CemFloor, CemAdaptSeconds, dt);
            var drive = _gain * 25f * _tail.Readiness;
            for (var i = 0; i < _cem.Length; i++) _network.SetDrive(_cem[i], drive * Mathf.Max(0f, _cemExcited[i] ? change : -change));

            _tail.Sense(Nodes[Nodes.Count - 1], Radii[Nodes.Count - 2], dt);
            AddReading(new SensorReading("Touch at the tail", _tail.Contact * 100f, "%", _tail.Contact));
            AddReading(new SensorReading("Hermaphrodite cuticle", _tail.Cue * 100f, "%", _tail.Cue));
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
