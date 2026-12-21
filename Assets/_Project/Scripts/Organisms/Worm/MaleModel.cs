using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The male: slimmer and shorter, with a tail of his own and the 93 neurons that go with it. He finds hermaphrodites
    // by what they leave on the ground and knows one by the touch of her cuticle; nothing tells him which worm she is.
    internal sealed class MaleModel : WormModel, ISuitor, IMaleWormPose, IPairable
    {
        private const int Last = WormAnatomy.Segments;
        // Males reverse more often on ground that holds ascr#3 evenly, from 1 pM (Srinivasan et al. 2008): the CEM answer
        // does not adapt away. Level felt, nM; current held per e-fold of concentration above it, and the answer to a
        // change, pA; receptor adaptation, s; the most a receptor current reaches, pA.
        private const float CemFloor = 0.001f;
        private const float CemHeld = 2.5f;
        private const float CemChange = 25f;
        private const float CemAdaptSeconds = 5f;
        private const float CemMostCurrent = 40f;
        // Of the CEMs about half answer ascarosides by depolarising and a quarter by the opposite, which cell does which
        // differing from male to male (Narayan et al. 2016).
        private const double CemExcited = 0.5;
        private const double CemInhibited = 0.25;
        // The volatile pheromone of hermaphrodites without sperm reaches his AWA through the receptor SRD-1, which she
        // does not make (Wan et al. 2019). How strongly, against diacetyl, is not known: the two are counted alike.
        private const float PheromoneAsDiacetyl = 1f;

        private readonly IMaleTail _tail;
        private readonly int[] _cem;
        private readonly float[] _cemAnswer;
        private SensoryFilter _cemFilter;

        public MaleModel(IMaleTail tail, WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
            : base(flesh, network, habitat, species, seed)
        {
            _tail = tail;
            _cem = CellGroups.OrEmpty(network.Connectome, "mate.scent");
            _cemAnswer = new float[_cem.Length];
            var draw = new System.Random(seed + 101);
            for (var i = 0; i < _cem.Length; i++)
            {
                var kind = draw.NextDouble();
                _cemAnswer[i] = kind < CemExcited ? 1f : kind < CemExcited + CemInhibited ? -1f : 0f;
            }

            AddChannel(new NeuralChannel("CEM", "ascarosides, male only", NeuralChannelKind.Sensory, _cem));
            AddChannel(new NeuralChannel("Rays", "touch of a body at the fan", NeuralChannelKind.Sensory, Cells(_tail.Rays)));
            AddChannel(new NeuralChannel("Hook and postcloacal", "HOA, HOB, PCA to PCC, the vulva", NeuralChannelKind.Sensory, Cells(_tail.Hook, _tail.Postcloacal)));
            AddChannel(new NeuralChannel("Spicule muscles", "protractors", NeuralChannelKind.Motor, Cells(_tail.Protractor)));
        }

        public float Spicules => _tail.Protraction;

        public IMate Partner => _tail.Partner;

        public override string Condition => _tail.Condition;

        // Males hold other males only a little (Weng et al. 2023).
        public override float CuticleCue => 0.1f;

        // He gives off mostly ascr#10 instead of ascr#3 (Izrayelit et al. 2012), which is not modelled.
        protected override float AscarosideRelease => 0f;

        protected override float AskShare => 1f;

        // In males ADL answers ascr#3 less (Jang et al. 2012).
        protected override float AdlShare => 0.3f;

        public void Meet(IReadOnlyList<IWormBody> worms) => _tail.Meet(worms, this);

        // The fan grips the body it is pressed to; it does not slip over it.
        public override bool Clings(int node) => node >= Last - 3 && _tail.Holds;

        // She is put alongside, with her neck at his tail.
        public (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate, bool otherFlank)
        {
            const float neck = 0.2f;
            const float aside = 0.06f;
            var axis = Posture.AxisAt(Last);
            var nodes = Frame.Nodes;
            return (nodes[Last] + Vector3.Cross(Vector3.up, axis) * (otherFlank ? -aside : aside) + axis * (neck * mate.BodyLength), axis);
        }

        protected override float ExtraReversal => _tail.Backing;

        // In his reconstruction the B-type neurons move the command balance a third as much per pA (0.009), and the
        // balance wavers two thirds as far. Scaled by that, he divides his time between forward and backward as she does.
        protected override float ForwardHoldCurrent => 1.2f;

        protected override float ForwardAgain => 0.006f;

        protected override float Stillness => _tail.Stillness;

        protected override void SenseMore(float dt)
        {
            // The CEMs of the head answer ascarosides: a held answer while they are there, more while they rise and less
            // while they fall, each cell in its own direction. After a mating his interest comes back as his answer to
            // touch does.
            var held = Mathf.Log(1f + Ascaroside / CemFloor);
            var change = _cemFilter.LogContrast(Ascaroside, CemFloor, CemAdaptSeconds, dt);
            var answer = Mathf.Clamp(SensoryGain * _tail.Readiness * (CemHeld * held + CemChange * change), -CemMostCurrent, CemMostCurrent);
            for (var i = 0; i < _cem.Length; i++) Network.SetDrive(_cem[i], answer * _cemAnswer[i]);

            _tail.Sense(Frame, dt);
            AddReading(new SensorReading("Touch at the tail", _tail.Contact * 100f, "%", _tail.Contact));
            AddReading(new SensorReading("Hermaphrodite cuticle", _tail.Cue * 100f, "%", _tail.Cue));
            AddReading(new SensorReading("Answer to a mate", _tail.Readiness * 100f, "%", _tail.Readiness));
        }

        protected override float AwaMore(Vector3 head) => PheromoneAsDiacetyl * Probe.Odor(Odorant.SexPheromone, head);

        protected override void ActMore(float dt) => _tail.Act(dt);

        protected override void BendMore(float[] rest) => _tail.Bend(rest, Posture.Spacing);

        protected override void CoupleMore(float dt) => _tail.Couple(Frame);

        protected override string Describe(string behaviour) => _tail.Describe(behaviour);

        private static int[] Cells(params IReadOnlyList<int>[] groups)
        {
            var cells = new List<int>();
            foreach (var group in groups) cells.AddRange(group);
            return cells.ToArray();
        }
    }
}
