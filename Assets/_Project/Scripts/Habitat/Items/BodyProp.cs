using SynapseWorld.Habitat.Building;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // A loose solid thing: its collider, and where it is drawn, either its own renderer on the same object or one
    // instance of a scattered batch.
    internal sealed class BodyProp : IHabitatProp
    {
        private const int CarriedLayer = 2;

        private readonly Transform _body;
        private readonly IScatterInstances _batch;
        private readonly int _instance;
        private readonly Quaternion _lie;
        private readonly float _lift;
        private readonly int _layer;

        // `lift` is how far the body's origin rests above the surface it lies on.
        public BodyProp(string label, float radius, Transform body, float lift, IScatterInstances batch = null, int instance = -1)
        {
            Label = label;
            Radius = radius;
            _body = body;
            _lift = lift;
            _batch = batch;
            _instance = instance;
            _lie = body.rotation;
            _layer = body.gameObject.layer;
        }

        public string Label { get; }

        public Vector3 Position => _body.position;

        public float Radius { get; }

        public void SetCarried(bool carried)
        {
            var layer = carried ? CarriedLayer : _layer;
            _body.gameObject.layer = layer;
            for (var i = 0; i < _body.childCount; i++) _body.GetChild(i).gameObject.layer = layer;
        }

        public void MoveTo(Vector3 point, Vector3 normal)
        {
            _body.SetPositionAndRotation(point + normal * _lift, Quaternion.FromToRotation(Vector3.up, normal) * _lie);
            if (_batch != null) _batch.SetMatrix(_instance, Matrix4x4.TRS(_body.position, _body.rotation, _body.lossyScale));
        }
    }
}
