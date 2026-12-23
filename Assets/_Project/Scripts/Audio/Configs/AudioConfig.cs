using UnityEngine;

namespace SynapseWorld.Audio.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float _volume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _roomTone = 0.18f;
        [SerializeField, Range(0f, 1f)] private float _water = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _wings = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _song = 0.4f;
        [SerializeField, Min(1f)] private float _nearDistance = 12f;
        [SerializeField, Min(10f)] private float _farDistance = 420f;
        [SerializeField, Range(8000, 48000)] private int _sampleRate = 44100;

        public float Volume => _volume;

        public float RoomTone => _roomTone;

        public float Water => _water;

        public float Wings => _wings;

        public float Song => _song;

        public float NearDistance => _nearDistance;

        public float FarDistance => _farDistance;

        public int SampleRate => _sampleRate;
    }
}
