using System;
using UnityEngine;

namespace SynapseWorld.Organisms.Configs
{
    // The measured parts of an animal's body, by name, each in the frame of its own joint: x right, y up, z forward, in
    // millimetres. Imported from a .swbody file (see tools/bodies).
    public sealed class BodyMeshes : ScriptableObject
    {
        [SerializeField] private Mesh[] _parts = Array.Empty<Mesh>();

        public Mesh Part(string name)
        {
            foreach (var part in _parts) if (part != null && part.name == name) return part;
            throw new ArgumentException($"The body has no part called {name}.", nameof(name));
        }

#if UNITY_EDITOR
        public void Configure(Mesh[] parts) => _parts = parts;
#endif
    }
}
