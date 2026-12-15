using System;
using System.Collections.Generic;
using SynapseWorld.Core.Extensions;
using UnityEngine;

namespace SynapseWorld.Audio
{
    internal sealed class AudioSourceFactory : IAudioSourceFactory, IDisposable
    {
        private readonly Transform _root;
        private readonly List<GameObject> _owned = new List<GameObject>();

        public AudioSourceFactory(Transform root) => _root = root;

        public AudioSource Create(string name, bool spatial, float near, float far)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            _owned.Add(go);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = near;
            source.maxDistance = far;
            source.dopplerLevel = 0f;
            return source;
        }

        public void Dispose()
        {
            foreach (var go in _owned) go.SafeDestroy();
            _owned.Clear();
        }
    }
}
