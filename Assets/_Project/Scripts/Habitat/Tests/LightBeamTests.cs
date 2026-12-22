using NUnit.Framework;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Fields;
using UnityEngine;

namespace SynapseWorld.Habitat.Tests
{
    public sealed class LightBeamTests
    {
        private const float Irradiance = 300f;
        private static readonly Vector3 Target = new Vector3(12f, 25f, -8f);

        private HabitatConfig _config;
        private StimulusField _field;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HabitatConfig>();
            _field = new StimulusField(_config, null, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void IsEvenInTheMiddle_AndEndsAtItsRadius()
        {
            _field.SetLightBeam(true, Target, Irradiance);
            var across = Vector3.Cross(_config.LampDirection, Vector3.forward).normalized * _config.BeamRadius;
            Assert.That(_field.BeamIrradiance(Target), Is.EqualTo(Irradiance));
            Assert.That(_field.BeamIrradiance(Target + across * 0.7f), Is.EqualTo(Irradiance).Within(0.1f));
            Assert.That(_field.BeamIrradiance(Target + across * 0.9f), Is.InRange(1f, Irradiance * 0.5f));
            Assert.That(_field.BeamIrradiance(Target + across * 1.01f), Is.Zero);
        }

        [Test]
        public void RunsParallelToTheLampsLight()
        {
            _field.SetLightBeam(true, Target, Irradiance);
            foreach (var along in new[] { -80f, -10f, 10f, 80f }) Assert.That(_field.BeamIrradiance(Target + _config.LampDirection * along), Is.EqualTo(Irradiance).Within(0.1f));
        }

        [Test]
        public void IsGoneWhenItIsSwitchedOff()
        {
            _field.SetLightBeam(true, Target, Irradiance);
            _field.SetLightBeam(false, Vector3.zero, 0f);
            Assert.That(_field.BeamIrradiance(Target), Is.Zero);
        }
    }
}
