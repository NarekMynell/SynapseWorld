using UnityEngine;

namespace SynapseWorld.Habitat.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Habitat Config", fileName = "HabitatConfig")]
    public sealed class HabitatConfig : ScriptableObject
    {
        [Header("Tank interior (mm)")]
        [SerializeField] private Vector3 _interiorSize = new Vector3(220f, 170f, 140f);
        [SerializeField, Min(1f)] private float _glassThickness = 4f;
        [SerializeField, Min(5f)] private float _soilDepth = 28f;
        [SerializeField] private Vector2 _poolCentre = new Vector2(60f, -18f);
        [SerializeField] private Vector2 _poolRadii = new Vector2(42f, 36f);
        [SerializeField, Min(1f)] private float _poolDepth = 22f;
        [SerializeField, Min(0f)] private float _waterBelowGround = 4f;
        [SerializeField] private int _seed = 20241214;
        [Tooltip("How the loose things lie once they have fallen. The editor writes it anew when the tank has changed.")]
        [SerializeField] private RestingPlaces _restingPlaces;

        [Header("Air field")]
        [SerializeField, Min(2f)] private float _airCell = 7f;
        [SerializeField, Min(1f)] private float _airUpdateHz = 10f;
        [Tooltip("Air exchanges through the lid mesh per minute.")]
        [SerializeField, Min(0f)] private float _ventilationPerMinute = 1.5f;

        [Header("Climate defaults")]
        [SerializeField] private float _airTemperature = 22f;
        [SerializeField, Range(0f, 1f)] private float _humidity = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _lightLevel = 0.8f;
        [SerializeField] private Vector4 _spectrum = new Vector4(0.08f, 0.32f, 0.36f, 0.30f);
        [SerializeField] private float _waterTemperature = 18f;
        [SerializeField] private float _salinity = 35f;
        [SerializeField, Range(0f, 1f)] private float _soilMoisture = 0.65f;
        [Tooltip("Real minutes for one simulated day when the day-night cycle runs.")]
        [SerializeField, Min(1f)] private float _dayLengthMinutes = 12f;
        [SerializeField] private Vector3 _lampDirection = new Vector3(-0.35f, -1f, 0.25f);
        [Tooltip("Irradiance at full lamp level, W/m^2.")]
        [SerializeField, Min(1f)] private float _lampIrradiance = 180f;
        [Tooltip("Shares of ultraviolet, blue, green and red in the experimenter's light beam, a cool white diode.")]
        [SerializeField] private Vector4 _beamSpectrum = new Vector4(0.01f, 0.37f, 0.36f, 0.26f);
        [Tooltip("From the middle of the light beam to where it ends, mm.")]
        [SerializeField, Min(0.5f)] private float _beamRadius = 14f;

        [Header("Rendering")]
        [SerializeField] private Shader _natureShader;
        [SerializeField] private Shader _waterShader;
        [SerializeField] private Shader _glassShader;
        [SerializeField] private Shader _overlayShader;
        [SerializeField] private Shader _translucentShader;

        [Header("Substances offered to the experimenter")]
        [SerializeField] private SubstanceDefinition[] _catalog = System.Array.Empty<SubstanceDefinition>();

        [Header("Substances already in the habitat")]
        [SerializeField] private SubstanceDefinition _banana;
        [SerializeField] private SubstanceDefinition _apple;
        [SerializeField] private SubstanceDefinition _yeast;
        [SerializeField] private SubstanceDefinition _bacteria;
        [SerializeField] private SubstanceDefinition _nectar;
        [SerializeField] private SubstanceDefinition _candy;

        public Vector3 InteriorSize => _interiorSize;

        public float GlassThickness => _glassThickness;

        public float SoilDepth => _soilDepth;

        public Vector2 PoolCentre => _poolCentre;

        public Vector2 PoolRadii => _poolRadii;

        public float PoolDepth => _poolDepth;

        public float WaterBelowGround => _waterBelowGround;

        public int Seed => _seed;

        public RestingPlaces RestingPlaces => _restingPlaces;

        public float AirCell => _airCell;

        public float AirUpdateHz => _airUpdateHz;

        public float VentilationPerMinute => _ventilationPerMinute;

        public float AirTemperature => _airTemperature;

        public float Humidity => _humidity;

        public float LightLevel => _lightLevel;

        public Vector4 Spectrum => _spectrum;

        public float WaterTemperature => _waterTemperature;

        public float Salinity => _salinity;

        public float SoilMoisture => _soilMoisture;

        public float DayLengthMinutes => _dayLengthMinutes;

        public Vector3 LampDirection => _lampDirection.normalized;

        public float LampIrradiance => _lampIrradiance;

        public Vector4 BeamSpectrum => _beamSpectrum;

        public float BeamRadius => _beamRadius;

        public Shader NatureShader => _natureShader;

        public Shader WaterShader => _waterShader;

        public Shader GlassShader => _glassShader;

        public Shader OverlayShader => _overlayShader;

        public Shader TranslucentShader => _translucentShader;

        public SubstanceDefinition[] Catalog => _catalog;

        public SubstanceDefinition Banana => _banana;

        public SubstanceDefinition Apple => _apple;

        public SubstanceDefinition Yeast => _yeast;

        public SubstanceDefinition Bacteria => _bacteria;

        public SubstanceDefinition Nectar => _nectar;

        public SubstanceDefinition Candy => _candy;
    }
}
