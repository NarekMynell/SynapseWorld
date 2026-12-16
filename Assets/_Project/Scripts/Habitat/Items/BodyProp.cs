using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // A stone, a twig or a dead leaf.
    internal sealed class BodyProp : IHeldProp
    {
        private readonly Mesh _mesh;

        public BodyProp(string label, float radius, Mesh mesh, ILooseBody loose)
        {
            Label = label;
            Radius = radius;
            Loose = loose;
            _mesh = mesh;
        }

        public string Label { get; }

        public SubstanceDefinition Substance => null;

        public Vector3 Position => Root.position;

        public float Radius { get; }

        public Transform Root => Loose.Body.transform;

        public ILooseBody Loose { get; }

        public void AppendShapes(List<DrawnShape> shapes) => shapes.Add(new DrawnShape(_mesh, Root.localToWorldMatrix));

        public void Lay(Vector3 point, Vector3 normal)
        {
        }
    }
}
