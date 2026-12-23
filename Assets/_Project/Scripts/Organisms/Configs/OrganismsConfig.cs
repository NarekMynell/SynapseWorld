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
        [SerializeField] private BodyMeshes _flyFemale;
        [SerializeField] private BodyMeshes _flyMale;
        [SerializeField] private Texture2D _flyWing;

        public SpeciesDefinition[] Species => _species;

        public Shader CreatureShader => _creatureShader;

        public Shader TranslucentShader => _translucentShader;

        public Shader OverlayShader => _overlayShader;

        public BodyMeshes FlyFemale => _flyFemale;

        public BodyMeshes FlyMale => _flyMale;

        // The veins of the wing: how far inside a vein a dot lies (red), how thick the membrane is (green), how much of the dot
        // is vein or hair (blue) and how much is wing (alpha).
        public Texture2D FlyWing => _flyWing;
    }
}
