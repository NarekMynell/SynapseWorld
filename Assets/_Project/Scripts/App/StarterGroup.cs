using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.App
{
    [System.Serializable]
    public struct StarterGroup
    {
        [SerializeField] private SpeciesDefinition _species;
        [SerializeField] private Vector3 _centre;
        [SerializeField, Min(0f)] private float _radius;
        [SerializeField, Min(0)] private int _count;

        public StarterGroup(SpeciesDefinition species, Vector3 centre, float radius, int count)
        {
            _species = species;
            _centre = centre;
            _radius = radius;
            _count = count;
        }

        public SpeciesDefinition Species => _species;

        public Vector3 Centre => _centre;

        public float Radius => _radius;

        public int Count => _count;
    }
}
