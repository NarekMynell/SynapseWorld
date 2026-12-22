namespace SynapseWorld.Interaction
{
    // A screen can have more pixels than its graphics card fills in time, and a browser does not say how long the card
    // works on a frame. What shows is that frames come late although the player had time to spare. Then half as many
    // pixels are tried, and kept only if the frames do come sooner. Later a finer picture is tried again, less and
    // less often while it proves too much.
    internal sealed class PictureResolution : IPictureResolution
    {
        // From one to the next the picture has 0.71 times the pixels.
        private static readonly float[] Shares = { 1f, 0.84f, 0.71f, 0.59f, 0.5f };
        private const int Coarser = 2;
        private const int Finer = -1;
        // Frames a judgement is made from, and those after a change that are left out of it.
        private const int Judged = 45;
        private const int Unsettled = 12;
        // Seconds between frames that are too many, and of them the least spent waiting for it to be the card's doing.
        private const float Late = 0.0205f;
        private const float Waiting = 0.004f;
        // The part of the time between frames that is left where fewer pixels were what was needed.
        private const float Worthwhile = 0.9f;
        // Nothing is judged by a frame this long: the page was hidden, or the browser made a pipeline.
        private const float Interrupted = 0.25f;
        private const float Patience = 15f;
        private const float MostPatience = 480f;

        private int _at;
        private int _tried;
        private float _before;
        private float _rest;
        private float _patience = Patience;
        private int _unsettled = Unsettled;
        private int _frames;
        private float _intervals;
        private float _works;

        public float Share => Shares[_at];

        public void Account(float interval, float work)
        {
            _rest -= interval;
            if (interval > Interrupted)
            {
                Restart();
                return;
            }

            if (_unsettled > 0)
            {
                _unsettled--;
                return;
            }

            _intervals += interval;
            _works += work;
            if (++_frames < Judged) return;
            var (between, atWork) = (_intervals / _frames, _works / _frames);
            Restart(0);
            if (_tried != 0) Settle(between);
            else if (between > Late && between - atWork > Waiting) Try(Coarser, between);
            else if (between <= Late) Try(Finer, between);
        }

        private void Try(int steps, float between)
        {
            var to = System.Math.Clamp(_at + steps, 0, Shares.Length - 1);
            if (to == _at || _rest > 0f) return;
            _tried = to - _at;
            _before = between;
            _at = to;
            Restart();
        }

        // The end of a trial.
        private void Settle(float between)
        {
            var finer = _tried < 0;
            var kept = finer ? between <= Late : between < _before * Worthwhile;
            if (!kept) _at -= _tried;
            _tried = 0;
            if (kept && finer) _patience = Patience;
            // A coarser picture that helped may not yet be coarse enough; anything else is given time.
            _rest = kept && !finer && between > Late ? 0f : _patience;
            if (!kept) _patience = System.Math.Min(_patience * 2f, MostPatience);
            Restart(kept ? 0 : Unsettled);
        }

        private void Restart(int unsettled = Unsettled)
        {
            _unsettled = unsettled;
            _frames = 0;
            _intervals = 0f;
            _works = 0f;
        }
    }
}
