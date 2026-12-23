using System;
using UnityEngine;

namespace SynapseWorld.Organisms.Configs
{
    // The body of an animal as one skin in the posture it was modelled in, near and from afar, and the frame of each of
    // the parts it is made of in that posture: x right, y up, z forward, in millimetres. The number of its part is in every
    // vertex (see SWParts.hlsl). Imported from a .swbody file (see tools/bodies).
    public sealed class BodyMeshes : ScriptableObject
    {
        [SerializeField] private Mesh[] _skins = Array.Empty<Mesh>();
        [SerializeField] private string[] _parts = Array.Empty<string>();
        [SerializeField] private Matrix4x4[] _frames = Array.Empty<Matrix4x4>();

        public int PartCount => _parts.Length;

        public Mesh Skin(string name)
        {
            foreach (var skin in _skins) if (skin != null && skin.name == name) return skin;
            throw new ArgumentException($"The body has no skin called {name}.", nameof(name));
        }

        public string PartName(int part) => _parts[part];

        // From the frame of the part to that of the body.
        public Matrix4x4 Frame(int part) => _frames[part];

#if UNITY_EDITOR
        public void Configure(Mesh[] skins, string[] parts, Matrix4x4[] frames)
        {
            _skins = skins;
            _parts = parts;
            _frames = frames;
        }
#endif
    }
}
