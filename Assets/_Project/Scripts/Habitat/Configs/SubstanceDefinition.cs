using UnityEngine;

namespace SynapseWorld.Habitat.Configs
{
    // Everything an animal can taste, smell or touch about a substance. Values are typical laboratory preparations.
    [CreateAssetMenu(menuName = "SynapseWorld/Substance", fileName = "Substance")]
    public sealed class SubstanceDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Substance";
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField] private SubstanceShape _shape = SubstanceShape.Drop;
        [SerializeField, Min(0.1f)] private float _radius = 3f;
        [SerializeField] private Color _color = new Color(0.9f, 0.9f, 0.9f, 0.6f);
        [SerializeField] private Color _secondaryColor = new Color(0.8f, 0.7f, 0.5f, 1f);

        [Header("Contact chemistry (mM)")]
        [SerializeField, Min(0f)] private float _sugar;
        [SerializeField, Min(0f)] private float _salt;
        [SerializeField, Min(0f)] private float _bitter;
        [SerializeField, Range(0f, 1f)] private float _water;
        [SerializeField, Min(0f)] private float _acid;
        [SerializeField, Range(0f, 1f)] private float _bacteria;
        [SerializeField, Range(0f, 1f)] private float _hardness = 0.1f;

        [Tooltip("Spread of the dissolved gradient in moist substrate, mm.")]
        [SerializeField, Min(0f)] private float _spread = 4f;

        [Header("Volatiles")]
        [SerializeField] private OdorEmission[] _odors = System.Array.Empty<OdorEmission>();

        [Header("Physical")]
        [Tooltip("Temperature relative to ambient, degrees C.")]
        [SerializeField] private float _temperatureOffset;

        [SerializeField, Min(0f)] private float _nutrition;

        public string DisplayName => _displayName;

        public string Description => _description;

        public SubstanceShape Shape => _shape;

        public float Radius => _radius;

        public Color Color => _color;

        public Color SecondaryColor => _secondaryColor;

        public float Sugar => _sugar;

        public float Salt => _salt;

        public float Bitter => _bitter;

        public float Water => _water;

        public float Acid => _acid;

        public float Bacteria => _bacteria;

        public float Hardness => _hardness;

        public float Spread => _spread;

        public OdorEmission[] Odors => _odors;

        public float TemperatureOffset => _temperatureOffset;

        public float Nutrition => _nutrition;

#if UNITY_EDITOR
        public void Configure(string displayName, string description, SubstanceShape shape, float radius, Color color, Color secondary,
            float sugar, float salt, float bitter, float water, float acid, float bacteria, float hardness, float spread,
            OdorEmission[] odors, float temperatureOffset, float nutrition)
        {
            _displayName = displayName;
            _description = description;
            _shape = shape;
            _radius = radius;
            _color = color;
            _secondaryColor = secondary;
            _sugar = sugar;
            _salt = salt;
            _bitter = bitter;
            _water = water;
            _acid = acid;
            _bacteria = bacteria;
            _hardness = hardness;
            _spread = spread;
            _odors = odors;
            _temperatureOffset = temperatureOffset;
            _nutrition = nutrition;
        }
#endif
    }
}
