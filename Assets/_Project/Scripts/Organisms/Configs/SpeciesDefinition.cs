using UnityEngine;

namespace SynapseWorld.Organisms.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Species", fileName = "Species")]
    public sealed class SpeciesDefinition : ScriptableObject
    {
        [SerializeField] private SpeciesKind _kind;
        [SerializeField] private string _commonName = "Organism";
        [SerializeField] private string _scientificName = "Genus species";
        [SerializeField] private string _stage = string.Empty;
        [SerializeField, TextArea] private string _summary = string.Empty;
        [SerializeField] private string _connectomeFile = string.Empty;
        [SerializeField] private string _connectomeCitation = string.Empty;
        [SerializeField] private HabitatNeed _habitat = HabitatNeed.Land;
        [SerializeField, Min(0.05f)] private float _bodyLength = 1f;
        [SerializeField, Min(1)] private int _maxCount = 20;
        [SerializeField] private Color _accent = Color.white;
        [Tooltip("The other sex of the animal, when the tank has it.")]
        [SerializeField] private SpeciesDefinition _mate;

        [Header("Neural model")]
        [Tooltip("Graded networks: synaptic noise current, pA. Spiking networks: background event rate, Hz. Whole-brain GPU network: size of one background synaptic event, mV.")]
        [SerializeField, Min(0f)] private float _neuralNoise = 2f;
        [Tooltip("Spiking networks: depolarisation per synapse unit, mV.")]
        [SerializeField, Min(0f)] private float _weightPerUnit = 0.275f;
        [SerializeField, Min(0f)] private float _adaptation;
        [SerializeField, Min(0f)] private float _sensoryGain = 1f;
        [Tooltip("Whole-brain GPU network: the share of the background that is left at the lowest arousal.")]
        [SerializeField, Range(0f, 1f)] private float _quietBackground = 0.6f;
        [Tooltip("Fly: how many times the rate of the forward neuron DNg100 counts in the nerve-cord model.")]
        [SerializeField, Min(0f)] private float _cruiseGain = 1f;

        public SpeciesKind Kind => _kind;

        public string CommonName => _commonName;

        public string ScientificName => _scientificName;

        public string Stage => _stage;

        public string Summary => _summary;

        public string ConnectomeFile => _connectomeFile;

        public string ConnectomeCitation => _connectomeCitation;

        public HabitatNeed Habitat => _habitat;

        public float BodyLength => _bodyLength;

        public int MaxCount => _maxCount;

        public Color Accent => _accent;

        public SpeciesDefinition Mate => _mate;

        public float NeuralNoise => _neuralNoise;

        public float WeightPerUnit => _weightPerUnit;

        public float Adaptation => _adaptation;

        public float SensoryGain => _sensoryGain;

        public float QuietBackground => _quietBackground;

        public float CruiseGain => _cruiseGain;

#if UNITY_EDITOR
        public void PairWith(SpeciesDefinition mate) => _mate = mate;

        public void Configure(SpeciesKind kind, string common, string scientific, string stage, string summary, string file, string citation,
            HabitatNeed habitat, float length, int maxCount, Color accent, float noise, float weight, float adaptation, float sensoryGain,
            float quietBackground = 0.6f, float cruiseGain = 1f)
        {
            _kind = kind;
            _commonName = common;
            _scientificName = scientific;
            _stage = stage;
            _summary = summary;
            _connectomeFile = file;
            _connectomeCitation = citation;
            _habitat = habitat;
            _bodyLength = length;
            _maxCount = maxCount;
            _accent = accent;
            _neuralNoise = noise;
            _weightPerUnit = weight;
            _adaptation = adaptation;
            _sensoryGain = sensoryGain;
            _quietBackground = quietBackground;
            _cruiseGain = cruiseGain;
        }
#endif
    }
}
