using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Configs
{
    [Serializable]
    public struct OdorEmission
    {
        [SerializeField] private Odorant _odorant;

        [Tooltip("Release rate, ppm x mm^3 per second.")]
        [SerializeField, Min(0f)] private float _rate;

        public OdorEmission(Odorant odorant, float rate)
        {
            _odorant = odorant;
            _rate = rate;
        }

        public Odorant Odorant => _odorant;

        public float Rate => _rate;
    }
}
