using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Counts the hours a worm has lived as a larva and makes its body the size they give it.
    internal sealed class LarvalLife : ILarvalLife
    {
        // How much a larva has to grow, hours, before its body is made the size it has reached.
        private const float SizeEveryHours = 0.01f;

        private readonly IWormGrowth _body;
        private readonly float _length, _girdle;
        private float _hours;
        // What it has grown by since its body was last made the size it has reached: the steps are too short to be added
        // to all its hours one by one.
        private float _ungrown;

        // Length, mm, and girth of the adult, against the adult hermaphrodite's; the hours it has lived as a larva: none for
        // a hatchling, WormLife.Grown for one set down full-grown.
        public LarvalLife(IWormGrowth body, float length, float girdle, float hours)
        {
            _body = body;
            _length = length;
            _girdle = girdle;
            _hours = hours;
        }

        public bool IsAdult => _hours < 0f || _hours >= WormLife.AdultHours;

        public bool IsGrown => _hours < 0f || _hours >= WormLife.FullHours;

        public string Stage => IsAdult ? string.Empty : $"larva, stage L{WormLife.Stage(_hours)}";

        public void Grow(float hours)
        {
            _ungrown += hours;
            if (_ungrown < SizeEveryHours) return;
            _hours += _ungrown;
            _ungrown = 0f;
            Resize();
        }

        public float Pass(float hours)
        {
            var left = hours - (WormLife.AdultHours - _hours);
            _hours = Mathf.Min(_hours + hours, WormLife.FullHours);
            Resize();
            return left;
        }

        private void Resize()
        {
            var share = WormLife.Length(_hours);
            _body.Resize(_length * share, _girdle * WormLife.Girth(share));
        }
    }
}
