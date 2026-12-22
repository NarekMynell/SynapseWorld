using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Direction is the balance of the command interneurons (AVB, PVC against AVA, AVD, AVE) and of the first interneurons
    // of the amphid senses (AIA, AIY against AIB), which noise tips over now and then as in the animal (Roberts et al.
    // 2016). Nothing here chooses a behaviour.
    internal sealed class WormCommand : IWormCommand
    {
        // Command balance (forward minus reversal activity) at which a reversal ends when it has just begun; it begins at
        // zero. The margin stands in for the plateau that keeps the backward command neurons active for a second or two,
        // and it fades by so much a second, so that reversals come in all lengths and none goes on for ever. Below the
        // least the forward command does not lead, however long the worm has backed.
        private const float ForwardAgain = 0.02f;
        private const float AgainFade = 0.004f;
        private const float ForwardLeast = 0.004f;
        private const float BalanceSeconds = 0.3f;
        // The first interneurons of the amphid senses set how often a worm reverses: AIB brings reversals on, AIY and AIA
        // hold them down (Gray et al. 2005; Larsch et al. 2015). Through the cells between, what they do never reaches the
        // command neurons of this network (a saturated AWC moves the command balance by 0.001), so their activity leans
        // on the balance directly. The most they lean on it either way is about as far as hers wavers by itself: a smell
        // that rises or falls makes reversals rarer or more frequent, as worms prolong their runs up a gradient and turn
        // more often down it (Pierce-Shimomura et al. 1999). Of a lean toward running only so much holds a reversal back:
        // with more, one touch in four of a worm that crawls on bacteria went unanswered.
        private const float SearchMost = 0.01f;
        private const float HoldBackMost = 0.005f;
        // Over how long their activity is taken, s: what the senses do to these cells lasts seconds, their noise a tenth of
        // one. How long after a reversal their lean toward the next one is back in full, s.
        private const float SearchSeconds = 1f;
        private const float SettleSeconds = 2f;
        // The deep turn that follows a reversal is theirs to bring on or to hold down as well (Gray et al. 2005): how much
        // of it there is by itself, and how much the most they lean adds or takes away.
        private const float TurnUsual = 0.8f;
        private const float TurnLean = 0.7f;
        // AIY has a hand in the gradual turns too (Kocabas et al. 2012). Here they come of how far the head swings: shallower
        // while these cells lean on running more than they lately have, deeper while they lean on it less, by this share at
        // the most; what they lately have is taken over so many seconds.
        private const float SwingLean = 0.45f;
        private const float LatelySeconds = 20f;

        private readonly INeuralReadout _neurons;
        private readonly WormNeurons _cells;
        private readonly float _searchRest, _searchWeight;
        private float _balance;
        private float _search;
        // How they have leant lately.
        private float _lately;
        // For how long the worm has gone the way it goes, s.
        private float _lasted = SettleSeconds;

        // The rest is AIA + AIY - AIB in a worm that crawls off food with nothing to smell, from which the three are
        // counted, and the weight that with which they lean on the command balance.
        public WormCommand(INeuralReadout neurons, WormNeurons cells, float searchRest, float searchWeight)
        {
            _neurons = neurons;
            _cells = cells;
            _searchRest = searchRest;
            _searchWeight = searchWeight;
        }

        public bool Forwards { get; private set; } = true;

        public float Drive { get; private set; }

        public float Turn { get; private set; }

        public float Steer { get; private set; }

        public void Decide(float dt, float extraReversal)
        {
            var forward = CellGroups.MeanActivity(_neurons, _cells.Forward);
            var reverse = CellGroups.MeanActivity(_neurons, _cells.Reverse) + extraReversal;
            var search = CellGroups.MeanActivity(_neurons, _cells.Aia) + CellGroups.MeanActivity(_neurons, _cells.Aiy) - CellGroups.MeanActivity(_neurons, _cells.Aib) - _searchRest;
            _search = Mathf.Lerp(_search, search, 1f - Mathf.Exp(-dt / SearchSeconds));
            _balance = Mathf.Lerp(_balance, forward - reverse, 1f - Mathf.Exp(-dt / BalanceSeconds));
            var lean = Mathf.Clamp(_searchWeight * _search, -SearchMost, SearchMost);
            _lately = Mathf.Lerp(_lately, lean, 1f - Mathf.Exp(-dt / LatelySeconds));
            Steer = SwingLean * (lean - _lately) / SearchMost;
            Turn = Mathf.Clamp01(TurnUsual - TurnLean * lean / SearchMost);
            // Coming back needs a margin, because the motor neurons of the running direction hold their own command up
            // through gap junctions.
            _lasted += dt;
            if (Forwards)
            {
                var settled = lean < 0f ? Mathf.Clamp01(_lasted / SettleSeconds) : 1f;
                if (_balance + Mathf.Min(lean, HoldBackMost) * settled < 0f) Head(false);
            }
            else if (_balance > ForwardLeast && _balance + lean > ForwardAgain - AgainFade * _lasted) Head(true);

            Drive = Mathf.Clamp01((Forwards ? forward : reverse) * 4f);
        }

        private void Head(bool forwards)
        {
            Forwards = forwards;
            _lasted = 0f;
        }
    }
}
