using NUnit.Framework;
using SynapseWorld.Simulation.Configs;
using UnityEngine;

namespace SynapseWorld.Simulation.Tests
{
    public sealed class SimulationPaceTests
    {
        private const float Frame = 1f / 60f;
        private SimulationConfig _config;
        private SimulationPace _pace;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SimulationConfig>();
            _pace = new SimulationPace(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void WorkWithinTheBudget_LeavesTimeAlone()
        {
            var step = Run(200, Frame, milliseconds: seconds => 300f * seconds);

            Assert.That(step, Is.EqualTo(Frame));
        }

        [Test]
        public void WorkBeyondTheBudget_TakesTheWholeBudgetAndNoMore()
        {
            const float price = 2400f;
            var step = Run(200, Frame, milliseconds: seconds => price * seconds);

            Assert.That(step * price, Is.EqualTo(_config.FrameBudgetMilliseconds).Within(1f).Percent);
        }

        [Test]
        public void OneSlowFrame_IsForgotten()
        {
            Run(60, Frame, seconds => 300f * seconds);
            _pace.Account(Frame, 150f, 1f);

            Assert.That(Run(60, Frame, seconds => 300f * seconds), Is.EqualTo(Frame));
        }

        [Test]
        public void WhenTheWorkGetsLess_TimeComesBack()
        {
            Run(200, Frame, seconds => 6000f * seconds);

            Assert.That(Run(200, Frame, seconds => 300f * seconds), Is.EqualTo(Frame));
        }

        [Test]
        public void WorkThatFallsBehind_IsGivenShorterStepsUntilItKeepsUp()
        {
            const float most = 0.004f;
            var step = 0f;
            for (var i = 0; i < 300; i++)
            {
                step = _pace.Take(Frame);
                _pace.Account(step, 0.1f, Mathf.Max(1f, step / most));
            }

            Assert.That(step, Is.EqualTo(most).Within(10f).Percent);
        }

        [Test]
        public void HoweverMuchThereIsToDo_TimeNeverStops()
        {
            var step = Run(400, Frame, seconds => 200f + 1e6f * seconds);

            Assert.That(step, Is.EqualTo(Frame * _config.MinimumThrottle).Within(0.1f).Percent);
        }

        private float Run(int frames, float wanted, System.Func<float, float> milliseconds)
        {
            var step = 0f;
            for (var i = 0; i < frames; i++)
            {
                step = _pace.Take(wanted);
                _pace.Account(step, milliseconds(step), 1f);
            }

            return step;
        }
    }
}
