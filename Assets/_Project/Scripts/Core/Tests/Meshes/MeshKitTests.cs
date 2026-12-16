using NUnit.Framework;
using SynapseWorld.Core.Meshes;
using UnityEngine;

namespace SynapseWorld.Core.Tests.Meshes
{
    // A closed mesh whose faces look inward still draws, but as its far inner wall: lighting, depth and intersections
    // are all subtly wrong. Every builder of a closed shape is checked here.
    public sealed class MeshKitTests
    {
        [Test]
        public void Ellipsoid_FacesLookOutward() => AssertOutward(MeshKit.Ellipsoid(new Vector3(1f, 0.6f, 1.4f)));

        [Test]
        public void Box_FacesLookOutward() => AssertOutward(MeshKit.Box(new Vector3(2f, 1f, 3f)));

        [Test]
        public void Rock_FacesLookOutward() => AssertOutward(MeshKit.Rock(1f, 3, 0.1f, 2));

        [Test]
        public void Tube_SidesAndCapsLookOutward()
        {
            AssertOutward(MeshKit.Tube(new[] { Vector3.zero, Vector3.forward * 0.2f }, new[] { 1f, 1f }, 16));
            AssertOutward(MeshKit.Tube(new[] { Vector3.zero, Vector3.forward * 4f }, new[] { 1f, 0.6f }, 16));
        }

        [Test]
        public void Loft_SidesAndCapsLookOutward() => AssertOutward(MeshKit.Loft(new[]
        {
            new LoftSection(-1f, 0.2f, 0.2f, 0.2f), new LoftSection(0f, 1f, 1f, 0.8f), new LoftSection(1f, 0.2f, 0.2f, 0.2f),
        }, 16));

        [Test]
        public void SawnEnds_AreLitAsPlanes()
        {
            var mesh = MeshKit.Tube(new[] { Vector3.zero, Vector3.up * 2f }, new[] { 1f, 1f }, 16);
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            var ends = triangles.Length - 16 * 3;
            for (var i = ends; i < triangles.Length; i++) Assert.That(Vector3.Dot(normals[triangles[i]], Vector3.up), Is.GreaterThan(0.999f));
            Object.DestroyImmediate(mesh);
        }

        // For a convex shape, every face normal points away from the centre.
        private static void AssertOutward(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var centre = mesh.bounds.center;
            var inward = 0;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]] - centre;
                var b = vertices[triangles[i + 1]] - centre;
                var c = vertices[triangles[i + 2]] - centre;
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) continue;
                if (Vector3.Dot(normal, (a + b + c) / 3f) < 0f) inward++;
            }

            Object.DestroyImmediate(mesh);
            Assert.That(inward, Is.Zero, "faces looking inward");
        }
    }
}
