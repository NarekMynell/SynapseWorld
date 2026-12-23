using System;
using System.Collections.Generic;
using MessagePipe;
using SynapseWorld.Audio.Configs;
using SynapseWorld.Core.Extensions;
using SynapseWorld.Habitat;
using SynapseWorld.Habitat.Messages;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Fly;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Audio
{
    // Everything the experimenter hears: the room, the seawater, flies' wing beats from where they fly, taps on glass
    // and substrate, the calibrated tone generator, and optionally the animals' own substrate vibrations.
    internal sealed class Soundscape : ISoundscape, IStartable, ILateTickable, IDisposable
    {
        // The carrier the song clips are made at, Hz; a song at another carrier is played at another pitch.
        private const float SongCarrier = 200f;
        private readonly float[] _toneBases = { 55f, 220f, 880f, 3520f, 14080f };

        private readonly AudioConfig _config;
        private readonly IAudioSourceFactory _sources;
        private readonly IHabitatLayout _layout;
        private readonly IStimulusReadout _stimuli;
        private readonly IOrganismRegistry _organisms;
        private readonly ISubscriber<HabitatTapped> _taps;
        private readonly Camera _listener;
        private readonly List<AudioClip> _clips = new List<AudioClip>();
        private readonly Dictionary<int, AudioSource> _wings = new Dictionary<int, AudioSource>();
        private readonly Stack<AudioSource> _idleWings = new Stack<AudioSource>();
        private readonly IFlySongs _flySongs;
        private readonly Dictionary<int, AudioSource> _songs = new Dictionary<int, AudioSource>();
        private readonly Stack<AudioSource> _idleSongs = new Stack<AudioSource>();
        private readonly List<int> _stale = new List<int>();
        private readonly AudioSource[] _oneShots = new AudioSource[4];
        private readonly AudioClip[] _tones = new AudioClip[5];
        private AudioSource _room, _water, _tone, _monitor;
        private AudioClip _wingClip, _pulseSong, _sineSong, _glass, _substrate;
        private IDisposable _subscription;
        private int _nextShot;

        public Soundscape(AudioConfig config, IAudioSourceFactory sources, IHabitatLayout layout, IStimulusReadout stimuli,
            IOrganismRegistry organisms, IFlySongs flySongs, ISubscriber<HabitatTapped> taps, Camera listener)
        {
            _flySongs = flySongs;
            _config = config;
            _sources = sources;
            _layout = layout;
            _stimuli = stimuli;
            _organisms = organisms;
            _taps = taps;
            _listener = listener;
            Volume = config.Volume;
        }

        public float Volume
        {
            get => AudioListener.volume;
            set => AudioListener.volume = Mathf.Clamp01(value);
        }

        public bool BioacousticMonitor { get; set; }

        public void Start()
        {
            var rate = _config.SampleRate;
            _room = Loop("Room", Own(Synthesis.RoomTone(rate, 6f, 11)), false, _config.RoomTone);
            _water = Loop("Seawater", Own(Synthesis.Water(rate, 5f, 17)), true, _config.Water);
            _water.transform.position = new Vector3(_layout.PoolCentre.x, _layout.WaterLevel, _layout.PoolCentre.z);
            _monitor = Loop("Contact microphone", Own(Synthesis.Contact(rate, 3f, 23)), false, 0f);
            _tone = _sources.Create("Tone generator", false, 1f, 1f);
            _tone.loop = true;
            for (var i = 0; i < _toneBases.Length; i++) _tones[i] = Own(Synthesis.Sine(rate, _toneBases[i], $"Tone {_toneBases[i]} Hz"));
            _wingClip = Own(Synthesis.Wingbeat(rate, 220f));
            _pulseSong = Own(Synthesis.PulseSong(rate, SongCarrier));
            _sineSong = Own(Synthesis.Sine(rate, SongCarrier, "Sine song"));
            _glass = Own(Synthesis.Knock(rate, true));
            _substrate = Own(Synthesis.Knock(rate, false));
            for (var i = 0; i < _oneShots.Length; i++) _oneShots[i] = _sources.Create("Tap", true, _config.NearDistance, _config.FarDistance);
            _subscription = _taps.Subscribe(OnTapped);
        }

        public void LateTick()
        {
            if (_tone == null) return;
            UpdateTone();
            UpdateWings();
            UpdateSongs();
            UpdateMonitor();
        }

        public void Dispose()
        {
            _subscription?.Dispose();
            foreach (var clip in _clips) clip.SafeDestroy();
            _clips.Clear();
        }

        private void OnTapped(HabitatTapped tap)
        {
            var source = _oneShots[_nextShot];
            _nextShot = (_nextShot + 1) % _oneShots.Length;
            source.transform.position = tap.Position;
            source.PlayOneShot(tap.OnGlass ? _glass : _substrate, Mathf.Clamp01(0.3f + tap.Strength * 0.7f));
        }

        private void UpdateTone()
        {
            if (!_stimuli.TonePlaying)
            {
                if (_tone.isPlaying) _tone.Stop();
                return;
            }

            var frequency = _stimuli.ToneFrequency;
            var index = 0;
            for (var i = 1; i < _toneBases.Length; i++) if (Mathf.Abs(Mathf.Log(frequency / _toneBases[i])) < Mathf.Abs(Mathf.Log(frequency / _toneBases[index]))) index = i;
            if (_tone.clip != _tones[index])
            {
                _tone.clip = _tones[index];
                _tone.Play();
            }

            if (!_tone.isPlaying) _tone.Play();
            _tone.pitch = frequency / _toneBases[index];
            _tone.volume = Mathf.InverseLerp(30f, 110f, _stimuli.ToneDecibels) * 0.6f;
        }

        // Each singing fly has a voice of its own where it stands: pulses or hum, at the pitch of its carrier.
        private void UpdateSongs()
        {
            _stale.Clear();
            foreach (var id in _songs.Keys) _stale.Add(id);
            var sung = _flySongs.Sung;
            for (var i = 0; i < sung.Count; i++)
            {
                var song = sung[i];
                _stale.Remove(song.Singer);
                if (!_songs.TryGetValue(song.Singer, out var source))
                {
                    source = _idleSongs.Count > 0 ? _idleSongs.Pop() : _sources.Create("Song", true, _config.NearDistance * 0.5f, _config.FarDistance);
                    source.loop = true;
                    source.volume = _config.Song;
                    _songs[song.Singer] = source;
                }

                var clip = song.Pulsed ? _pulseSong : _sineSong;
                if (source.clip != clip || !source.isPlaying)
                {
                    source.clip = clip;
                    source.Play();
                }

                source.transform.position = song.Position;
                source.pitch = song.Carrier / SongCarrier;
            }

            foreach (var id in _stale)
            {
                var source = _songs[id];
                source.Stop();
                _idleSongs.Push(source);
                _songs.Remove(id);
            }
        }

        private void UpdateWings()
        {
            _stale.Clear();
            foreach (var id in _wings.Keys) _stale.Add(id);
            var organisms = _organisms.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                if (!(organisms[i] is IAcousticSource acoustic) || acoustic.WingbeatFrequency <= 0f) continue;
                var id = organisms[i].Id;
                _stale.Remove(id);
                if (!_wings.TryGetValue(id, out var source))
                {
                    source = _idleWings.Count > 0 ? _idleWings.Pop() : _sources.Create("Wings", true, _config.NearDistance * 0.5f, _config.FarDistance);
                    source.clip = _wingClip;
                    source.loop = true;
                    source.volume = _config.Wings;
                    source.Play();
                    _wings[id] = source;
                }

                source.transform.position = acoustic.Position;
                source.pitch = acoustic.WingbeatFrequency / 220f;
            }

            foreach (var id in _stale)
            {
                var source = _wings[id];
                source.Stop();
                _idleWings.Push(source);
                _wings.Remove(id);
            }
        }

        private void UpdateMonitor()
        {
            if (!BioacousticMonitor)
            {
                _monitor.volume = 0f;
                return;
            }

            var listener = _listener.transform.position;
            var level = 0f;
            var organisms = _organisms.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                if (!(organisms[i] is IAcousticSource acoustic)) continue;
                var distance = Vector3.Distance(listener, acoustic.Position);
                level += acoustic.Footfall * Mathf.Clamp01(30f / Mathf.Max(distance, 1f));
            }

            _monitor.volume = Mathf.Clamp01(level) * 0.8f;
            _monitor.pitch = 0.8f + Mathf.Clamp01(level) * 0.6f;
        }

        private AudioSource Loop(string name, AudioClip clip, bool spatial, float volume)
        {
            var source = _sources.Create(name, spatial, _config.NearDistance * 4f, _config.FarDistance * 1.5f);
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.Play();
            return source;
        }

        private AudioClip Own(AudioClip clip)
        {
            _clips.Add(clip);
            return clip;
        }
    }
}
