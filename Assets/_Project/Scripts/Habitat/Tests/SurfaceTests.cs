using NUnit.Framework;
using SynapseWorld.Habitat.Fields;
using UnityEngine;

namespace SynapseWorld.Habitat.Tests
{
    // A flat floor, far from anything the open scene may hold, with one cushion of moss on it.
    public sealed class SurfaceTests
    {
        private const float Floor = 5000f;
        private const float Moss = 2.2f;

        private GameObject _floor;
        private Surface _surface;

        [SetUp]
        public void SetUp()
        {
            _floor = new GameObject("Floor", typeof(BoxCollider)) { layer = LayerMask.NameToLayer(HabitatLayers.Habitat) };
            _floor.GetComponent<BoxCollider>().size = new Vector3(40f, 1f, 40f);
            _floor.transform.position = new Vector3(0f, Floor - 0.5f, 0f);
            Physics.SyncTransforms();
            var relief = new ReliefMap();
            relief.Add(new Vector3(0f, Floor + 0.4f, 0f), 2f, Moss - 0.4f);
            _surface = new Surface(new DryFloor(), relief);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_floor);

        // The height at which a fly stands on the moss, and as far down as it feels for footing: short of the floor.
        [TestCase(0f, 3.4f, 2.5f, true, Moss)]
        [TestCase(0f, 3.4f, 1.1f, false, 0f)]
        [TestCase(0f, 1.4f, 2.5f, true, Moss)]
        [TestCase(5f, 3.4f, 2.5f, false, 0f)]
        [TestCase(5f, 2.4f, 2.5f, true, 0f)]
        public void FindsMossWhereItStandsAndNothingPastItsReach(float x, float height, float distance, bool found, float top)
        {
            var met = _surface.Cast(new Vector3(x, Floor + height, 0f), Vector3.down, distance, false, out var contact);
            Assert.That(met, Is.EqualTo(found));
            if (found) Assert.That(contact.Point.y - Floor, Is.EqualTo(top).Within(0.01f));
        }

        [Test]
        public void GroundCarriesTheMossOnIt()
        {
            Assert.That(_surface.Ground(new Vector3(0f, Floor + 3f, 0f), 0f) - Floor, Is.EqualTo(Moss).Within(0.01f));
            Assert.That(_surface.Ground(new Vector3(5f, Floor + 3f, 0f), 0f) - Floor, Is.EqualTo(0f).Within(0.01f));
        }

        private sealed class DryFloor : IHabitatLayout
        {
            public Bounds Interior => new Bounds(new Vector3(0f, Floor, 0f), Vector3.one * 100f);

            public Vector3 PoolCentre => default;

            public Vector2 PoolRadii => default;

            public float WaterLevel => Floor - 10f;

            public float GroundHeight(float x, float z) => Floor;

            public bool IsSubmerged(Vector3 position) => false;

            public bool IsInPool(float x, float z) => false;
        }
    }
}
