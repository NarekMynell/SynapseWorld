using System.Collections.Generic;
using NUnit.Framework;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Items;
using UnityEngine;

namespace SynapseWorld.Habitat.Tests
{
    public sealed class KnownRestTests
    {
        private static readonly Vector3 Fallen = new Vector3(0.5f, -6f, 0.2f);
        private static readonly Quaternion Turned = Quaternion.Euler(20f, 70f, -35f);

        private readonly List<GameObject> _objects = new List<GameObject>();
        private RestingPlaces _places;

        [SetUp]
        public void SetUp()
        {
            _places = ScriptableObject.CreateInstance<RestingPlaces>();
            var rest = new KnownRest(_places);
            var things = Strewn(3, Vector3.zero);
            Assert.That(rest.TryLay(things), Is.False, "nothing is known yet");
            foreach (var thing in things) thing.Body.transform.SetPositionAndRotation(thing.Body.transform.position + Fallen, Turned);
            Physics.SyncTransforms();
            rest.Learn(things);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _objects) Object.DestroyImmediate(made);
            _objects.Clear();
            Object.DestroyImmediate(_places);
        }

        [Test]
        public void LaysTheSameThingsTheWayTheyCameToRest()
        {
            var things = Strewn(3, Vector3.one * 0.01f);
            Assert.That(new KnownRest(_places).TryLay(things), Is.True);
            for (var i = 0; i < things.Count; i++)
            {
                var lying = things[i].Body.transform;
                Assert.That(Vector3.Distance(lying.position, Start(i) + Fallen), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(lying.rotation, Turned), Is.LessThan(0.1f));
            }
        }

        [TestCase(3, 1f)]
        [TestCase(4, 0f)]
        public void LeavesAnotherTankAlone(int count, float moved)
        {
            var things = Strewn(count, Vector3.right * moved);
            Assert.That(new KnownRest(_places).TryLay(things), Is.False);
            Assert.That(things[1].Body.transform.position, Is.EqualTo(Start(1) + Vector3.right * moved));
        }

        private static Vector3 Start(int i) => new Vector3(i * 4f, 10f, i);

        private List<ILooseBody> Strewn(int count, Vector3 moved)
        {
            var things = new List<ILooseBody>();
            for (var i = 0; i < count; i++)
            {
                var thing = new GameObject("Thing");
                _objects.Add(thing);
                thing.transform.position = Start(i) + moved;
                var body = thing.AddComponent<Rigidbody>();
                body.isKinematic = true;
                things.Add(new LooseBody(body, new Collider[0], 1f, null));
            }

            Physics.SyncTransforms();
            return things;
        }
    }
}
