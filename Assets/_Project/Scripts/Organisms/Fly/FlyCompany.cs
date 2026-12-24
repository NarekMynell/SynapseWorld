using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal sealed class FlyCompany : IFlyCompany, IFlySongs
    {
        // The song is the air moved by one wing, a dipole: near it, the speed of the air falls with the cube of the distance
        // (Bennet-Clark 1971). So fast at so far from the singer, mm/s and mm; nearer it is no louder. Set so that a song is
        // heard within about five millimetres, and drives the hearing cells at 95 Hz from as near as it gets: at ten times
        // this speed the giant fibre, which the antenna also reaches, fired at 30 Hz and females took off from the singer.
        private const float SongSpeed = 0.3f;
        private const float SongNear = 2f;

        private readonly List<IFlyBody> _flies = new List<IFlyBody>();
        private readonly List<int> _numbers = new List<int>();
        private readonly List<FlySong> _sung = new List<FlySong>();
        private int _numbered;

        public IReadOnlyList<IFlyBody> Flies => _flies;

        // How strongly air moving at a speed, mm/s, moves an antenna, 0 to 1: from a hundredth of a millimetre a second on,
        // in full at three.
        public static float Heard(float speed) => Mathf.Clamp01(Mathf.Log10(Mathf.Max(speed, 1e-4f) / 0.01f) / 2.5f);

        public IReadOnlyList<FlySong> Sung
        {
            get
            {
                _sung.Clear();
                for (var i = 0; i < _flies.Count; i++)
                {
                    if (_flies[i].Song > 0f) _sung.Add(new FlySong(_numbers[i], _flies[i].Position, _flies[i].Song, _flies[i].SongPulsed));
                }

                return _sung;
            }
        }

        public void Join(IFlyBody fly)
        {
            _flies.Add(fly);
            _numbers.Add(++_numbered);
        }

        public void Leave(IFlyBody fly)
        {
            var at = _flies.IndexOf(fly);
            if (at < 0) return;
            _flies.RemoveAt(at);
            _numbers.RemoveAt(at);
        }

        public float SongAt(Vector3 point, IFlyBody listener, out float carrier)
        {
            var loudest = 0f;
            carrier = 0f;
            foreach (var fly in _flies)
            {
                if (fly.Song <= 0f || ReferenceEquals(fly, listener)) continue;
                var near = SongNear / Mathf.Max(SongNear, Vector3.Distance(point, fly.Position));
                var speed = SongSpeed * near * near * near;
                if (speed <= loudest) continue;
                loudest = speed;
                carrier = fly.Song;
            }

            return loudest;
        }
    }
}
