using SynapseWorld.Habitat.Building;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // A loose solid thing: its collider, and where it is drawn, either its own renderer on the same object or one
    // instance of a scattered batch. It is a rigid body: carried, it is out of the world; let go, it falls.
    internal sealed class BodyProp : IHabitatProp
    {
        private const int CarriedLayer = 2;

        private readonly Transform _body;
        private readonly IScatterInstances _batch;
        private readonly int _instance;
        private readonly Quaternion _lie;
        private readonly float _lift;
        private readonly int _layer;
        private readonly RigidProp _rigid;

        // `lift` is how far the body's origin rests above the surface it lies on.
        public BodyProp(string label, float radius, Transform body, float lift, IPropRegistry registry, IScatterInstances batch = null, int instance = -1)
        {
            Label = label;
            Radius = radius;
            _body = body;
            _lift = lift;
            _batch = batch;
            _instance = instance;
            _lie = body.rotation;
            _layer = body.gameObject.layer;
            _rigid = new RigidProp(body.gameObject, registry, Draw);
        }

        public string Label { get; }

        public Vector3 Position => _body.position;

        public float Radius { get; }

        public void SetCarried(bool carried)
        {
            var layer = carried ? CarriedLayer : _layer;
            _body.gameObject.layer = layer;
            for (var i = 0; i < _body.childCount; i++) _body.GetChild(i).gameObject.layer = layer;
            if (carried) _rigid.Hold();
            else _rigid.Release();
        }

        // Held a little above the surface under the pointer, so it falls the last bit when let go.
        public void MoveTo(Vector3 point, Vector3 normal) =>
            _rigid.Place(point + normal * (_lift + Radius * 0.3f + 0.5f), Quaternion.FromToRotation(Vector3.up, normal) * _lie);

        private void Draw()
        {
            if (_batch != null) _batch.SetMatrix(_instance, Matrix4x4.TRS(_body.position, _body.rotation, _body.lossyScale));
        }
    }
}
