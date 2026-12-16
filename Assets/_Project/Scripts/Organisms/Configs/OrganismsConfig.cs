using UnityEngine;

namespace SynapseWorld.Organisms.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Organisms Config", fileName = "OrganismsConfig")]
    public sealed class OrganismsConfig : ScriptableObject
    {
        [SerializeField] private SpeciesDefinition[] _species = System.Array.Empty<SpeciesDefinition>();
        [SerializeField] private Shader _creatureShader;
        [SerializeField] private Shader _translucentShader;
        [SerializeField] private Shader _overlayShader;
        [SerializeField] private BodyMeshes _flyBody;

        public SpeciesDefinition[] Species => _species;

        public Shader CreatureShader => _creatureShader;

        public Shader TranslucentShader => _translucentShader;

        public Shader OverlayShader => _overlayShader;

        public BodyMeshes FlyBody => _flyBody;
    }
}
