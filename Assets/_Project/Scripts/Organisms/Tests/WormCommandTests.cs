using System.IO;
using NUnit.Framework;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Worm;

namespace SynapseWorld.Organisms.Tests
{
    // Which way a worm goes, for neurons that are as active as a test sets them.
    public sealed class WormCommandTests
    {
        private const float Step = 0.02f;
        private const float Forward = 0.1f;

        private sealed class Neurons : INeuralReadout
        {
            private readonly float[] _activity;

            public Neurons(IConnectome connectome)
            {
                Connectome = connectome;
                _activity = new float[connectome.CellCount];
            }

            public IConnectome Connectome { get; }

            public void Set(int[] cells, float activity)
            {
                foreach (var cell in cells) _activity[cell] = activity;
            }

            public float Activity(int cell) => _activity[cell];

            public float Output(int cell) => 0f;

            public void Watch(int[] cells)
            {
            }
        }

        private WormNeurons _cells;
        private Neurons _neurons;
        private WormCommand _command;

        [SetUp]
        public void SetUp()
        {
            var connectome = new ConnectomeFactory().Create(File.ReadAllBytes(Path.Combine("Assets", "StreamingAssets", "Connectomes", "celegans.cnx")));
            _cells = new WormNeurons(connectome);
            _neurons = new Neurons(connectome);
            _command = new WormCommand(_neurons, _cells, 0f, 0.25f);
            Balance(0.02f);
            Wait(5f);
        }

        [Test]
        public void Reversal_BeginsWhenTheBackwardCommandLeads_AndGoesOnUntilItsMarginHasFaded()
        {
            Assert.That(_command.Forwards, Is.True);
            Balance(-0.02f);
            Wait(1f);
            Assert.That(_command.Forwards, Is.False);

            // Half the margin at which a fresh reversal would end.
            Balance(0.01f);
            Wait(0.5f);
            Assert.That(_command.Forwards, Is.False);
            Wait(5f);
            Assert.That(_command.Forwards, Is.True);
        }

        [Test]
        public void Reversal_DoesNotEndWhileTheBackwardCommandLeads()
        {
            Balance(-0.02f);
            Wait(60f);
            Assert.That(_command.Forwards, Is.False);
        }

        [Test]
        public void WhatTheTailAdds_TurnsTheWormBack()
        {
            Wait(1f, 0.05f);
            Assert.That(_command.Forwards, Is.False);
        }

        [Test]
        public void LeanTowardRunning_HoldsBackAFaintReversal_ButNotATouch()
        {
            _neurons.Set(_cells.Aiy, 0.5f);
            Balance(-0.004f);
            Wait(5f);
            Assert.That(_command.Forwards, Is.True);

            Balance(-0.02f);
            Wait(1f);
            Assert.That(_command.Forwards, Is.False);
        }

        [Test]
        public void LeanTowardReversing_BringsOneOn_AndADeeperTurnAfterIt()
        {
            var usual = _command.Turn;
            Balance(0.005f);
            Wait(5f);
            Assert.That(_command.Forwards, Is.True);

            _neurons.Set(_cells.Aib, 0.5f);
            Wait(5f);
            Assert.That(_command.Forwards, Is.False);
            Assert.That(_command.Turn, Is.GreaterThan(usual));
        }

        [Test]
        public void RisingLean_MakesTheSwingsOfTheHeadShallower_UntilItIsUsual()
        {
            _neurons.Set(_cells.Aia, 0.5f);
            Wait(3f);
            Assert.That(_command.Steer, Is.GreaterThan(0.2f));
            Wait(120f);
            Assert.That(_command.Steer, Is.EqualTo(0f).Within(0.01f));
        }

        private void Balance(float balance)
        {
            _neurons.Set(_cells.Forward, Forward);
            _neurons.Set(_cells.Reverse, Forward - balance);
        }

        private void Wait(float seconds, float extraReversal = 0f)
        {
            for (var t = 0f; t < seconds; t += Step) _command.Decide(Step, extraReversal);
        }
    }
}
