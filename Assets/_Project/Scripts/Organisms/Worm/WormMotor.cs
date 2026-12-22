using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // Between the nervous system and the joints: the stretch receptors of the motor neurons, and the body-wall muscles.
    //   Stretch. Bends are counted in units of the body length, toward the back positive. The motor neurons of the head
    //   (SMD, RMD) are driven on one side until the bend of the neck, felt with a little of its rate of change, passes a
    //   threshold; then the drive goes to the other side (Ji et al. 2021; that the switch has two states is the model's:
    //   these cells have no plateau of their own here). The B-type neurons of the cord feel the bend a tenth of a body
    //   ahead of the muscles they end on and are excited by a bend to their own side (Wen et al. 2012). Going backward
    //   the wave starts at the other end: the A type oscillates by itself in the animal (Gao et al. 2018), and here those
    //   of the rear are switched by the bend of the tail as the head is by that of the neck, while those further forward
    //   feel the bend behind them.
    //   Muscle. Each of the 24 rows pulls by the difference between its dorsal and ventral cells, through whatever the
    //   connectome puts between the motor neurons and them: excitation from the A, B and head motor neurons, and the
    //   cross-inhibition of the D type. The two sides of the reconstruction are not in balance (11 VB against 7 DB, 13 VD
    //   against 6 DD, every synapse alike), some rows get several times what others do, and what evens that out in the
    //   animal is not known: a row's pull is counted between the two ends its difference has lately swung between, kept
    //   apart for crawling forward and backward.
    internal sealed class WormMotor : IWormMotor
    {
        private const int Last = WormAnatomy.Segments;
        private const int NodeCount = WormAnatomy.Nodes;
        private const int Rows = WormAnatomy.MuscleRows;
        // The bend the muscles of one side ask for, the bend at which the head's drive changes sides, and the weight of
        // the rate of bending in what is felt, s (Ji et al. 2021).
        private const float MuscleCurvature = 10.5f;
        private const float HeadSwitch = 7f;
        private const float RateWeight = 0.046f;
        private const float RateSeconds = 0.03f;
        // The longest one side stays driven when the bend it asks for cannot be reached, s: a plateau ends by itself.
        private const float HeadPlateau = 2.5f;
        // The same two for the tail. Its bend is counted from its own average over a few seconds, so that a tail held to
        // one side by what it lies against still swings.
        private const float TailSwitch = 3f;
        private const float TailPlateau = 0.9f;
        private const float TailHeldSeconds = 3f;
        // The deep turn that follows a reversal (the omega turn): the head's first swing goes to the belly (RIV gives it
        // that side) and is held far longer than a swing of the wave (SMD gives it its depth; Gray, Hill & Bargmann 2005).
        // How long at the most, s, and the backing, s, from which a turn follows and after which it is a whole one.
        private const float TurnSeconds = 2.5f;
        private const float TurnAfterBacking = 0.5f;
        private const float WholeTurnAfterBacking = 2.5f;
        // Current into a motor neuron at a full answer of its stretch receptor, pA. The A type gets twice that of the B
        // type, which its command holds up through gap junctions besides.
        private const float ForwardCurrent = 8f;
        private const float BackwardCurrent = 16f;
        // Current into a motor neuron of the head or the tail while its side is the driven one, pA: a plateau, far above a
        // graded answer.
        private const float PlateauCurrent = 20f;
        // The stretch of body whose bend a motor neuron of the cord feels, ahead of its muscles or behind them, as a share
        // of the body: 80 and 120 um in a worm of 1 mm, within the 200 um over which a bend is passed on (Wen et al. 2012).
        private const float ReachAhead = 0.08f;
        private const float ReachBehind = 0.12f;
        // The bend there at which that answer is full.
        private const float FullStretch = 1.8f;
        private const float MuscleSeconds = 0.15f;
        // How soon the ends between which a row's difference swings follow it outward, and back in, s; the least half of
        // the way between them that counts as the row pulling with all its strength, in activity.
        private const float OutwardSeconds = 0.5f;
        private const float InwardSeconds = 5f;
        private const float LeastPull = 0.004f;
        // Stiffness of a joint held by working muscle against the drag of the ground across a millimetre of body, mm^4/s
        // for a body of 1 mm. It sets how fast a bend can grow against the ground, and with that how often the head swings.
        private const float BendingRate = 4.5e-4f;
        // The stretch of neck whose bend switches the head, the stretch of tail that does so going backward, and from
        // where on the A-type neurons are switched, as shares of the body.
        private const float NeckFrom = 0.03f;
        private const float NeckTo = 0.25f;
        private const float TailFrom = 0.7f;
        private const float TailTo = 0.92f;
        private const float RearFrom = 0.6f;
        private const float SharpTurn = 3f;
        // Half the stretch of body that the muscles of one motor neuron bend, as a share of the body.
        private const float OwnHalf = 0.04f;
        // The muscle cells grow smaller toward the tail: how strongly the last row bends the body, against the first.
        private const float LastRowStrength = 0.7f;
        // How fast a stretch receptor of the cord gets used to a bend that lasts, s, and how much of its answer stays.
        private const float AdaptSeconds = 2f;
        private const float HeldShare = 0.3f;
        // The body-wall muscles run from behind the lips to the anus; the tail spike behind it has none and trails.
        private const float MusclesFrom = 0.02f;
        private const float MusclesTo = 0.92f;
        // How stiff a stretch of body without working muscle is, against one with.
        private const float PassiveShare = 0.3f;

        private readonly int[][] _rowDorsal = new int[Rows][];
        private readonly int[][] _rowVentral = new int[Rows][];
        private readonly float[] _pull = new float[Rows];
        // The two ends between which the difference of each row swings, crawling forward and backward, and for how long the
        // worm has crawled that way.
        private readonly float[] _highForward = new float[Rows], _lowForward = new float[Rows];
        private readonly float[] _highBackward = new float[Rows], _lowBackward = new float[Rows];
        private float _forwardSeconds, _backwardSeconds;
        private readonly float[] _bend = new float[NodeCount];
        private readonly float[] _bendRate = new float[NodeCount];
        private readonly float[] _felt = new float[NodeCount];
        private readonly INeuralNetwork _network;
        private readonly IWormPosture _posture;
        // Which way a bend toward the back turns the joints, as the animal lies.
        private readonly float _toBack;
        private readonly MotorUnit[] _headUnits, _forwardUnits, _backwardUnits, _rearUnits;
        // What each stretch receptor of the cord has got used to, and the tail to.
        private readonly float[] _forwardUsed, _backwardUsed;
        private float _tailUsed;
        private float _headSide = 1f;
        private float _tailSide = 1f;
        private float _headDwell, _tailDwell;
        private float _turn;
        private float _backedSeconds, _turnLeft;

        public WormMotor(INeuralNetwork network, WormNeurons cells, IWormPosture posture, float belly)
        {
            _network = network;
            _posture = posture;
            _toBack = -belly;
            var connectome = network.Connectome;
            var names = connectome.Cells.Names;
            var dorsal = new List<int>[Rows];
            var ventral = new List<int>[Rows];
            for (var r = 0; r < Rows; r++)
            {
                dorsal[r] = new List<int>();
                ventral[r] = new List<int>();
            }

            var rowOf = new int[names.Length];
            var sideOf = new float[names.Length];
            for (var cell = 0; cell < names.Length; cell++)
            {
                rowOf[cell] = -1;
                var name = names[cell];
                if (name.Length != 5 || name[0] != 'M' || (name[1] != 'D' && name[1] != 'V') || (name[2] != 'L' && name[2] != 'R')) continue;
                if (!int.TryParse(name.Substring(3), out var row) || row < 1 || row > Rows) continue;
                rowOf[cell] = row - 1;
                sideOf[cell] = name[1] == 'D' ? 1f : -1f;
                (name[1] == 'D' ? dorsal : ventral)[row - 1].Add(cell);
            }

            for (var r = 0; r < Rows; r++)
            {
                _rowDorsal[r] = dorsal[r].ToArray();
                _rowVentral[r] = ventral[r].ToArray();
            }

            _headUnits = Units(connectome, rowOf, sideOf, Join(cells.HeadDorsal, cells.NeckDorsal), Join(cells.HeadVentral, cells.NeckVentral));
            _forwardUnits = Units(connectome, rowOf, sideOf, cells.DorsalB, cells.VentralB);
            var backward = Units(connectome, rowOf, sideOf, cells.DorsalA, cells.VentralA);
            _backwardUnits = Array.FindAll(backward, unit => unit.Field < RearFrom);
            _rearUnits = Array.FindAll(backward, unit => unit.Field >= RearFrom);
            _forwardUsed = new float[_forwardUnits.Length];
            _backwardUsed = new float[_backwardUnits.Length];
        }

        // Each motor neuron with the side of the body it pulls to and where along the body its muscles lie, both read
        // from its neuromuscular junctions.
        private static MotorUnit[] Units(IConnectome connectome, int[] rowOf, float[] sideOf, int[] dorsalCells, int[] ventralCells)
        {
            var chemical = connectome.Chemical;
            var units = new List<MotorUnit>();
            for (var pass = 0; pass < 2; pass++)
            {
                foreach (var cell in pass == 0 ? dorsalCells : ventralCells)
                {
                    float toDorsal = 0f, toVentral = 0f, weight = 0f, place = 0f;
                    for (var k = chemical.RowStart[cell]; k < chemical.RowStart[cell + 1]; k++)
                    {
                        var row = rowOf[chemical.Targets[k]];
                        if (row < 0) continue;
                        var w = Mathf.Abs(chemical.Weights[k]);
                        if (sideOf[chemical.Targets[k]] > 0f) toDorsal += w;
                        else toVentral += w;
                        weight += w;
                        place += w * Mathf.Lerp(MusclesFrom, MusclesTo, (row + 0.5f) / Rows);
                    }

                    if (weight <= 0f) continue;
                    units.Add(new MotorUnit(cell, toDorsal >= toVentral ? 1f : -1f, place / weight, 1f));
                }
            }

            // The cells of one side share the length of the body between them, and a cell's stretch receptor is as long as
            // its share: where one side has fewer cells, each of them carries more of the current.
            var dorsal = 0;
            foreach (var unit in units) if (unit.Side > 0f) dorsal++;
            var ventral = units.Count - dorsal;
            if (dorsal == 0 || ventral == 0) return units.ToArray();
            var even = 0.5f * units.Count;
            for (var i = 0; i < units.Count; i++)
                units[i] = new MotorUnit(units[i].Cell, units[i].Side, units[i].Field, even / (units[i].Side > 0f ? dorsal : ventral));
            return units.ToArray();
        }

        public bool IsTurning => Mathf.Abs(_turn) > SharpTurn;

        // The stretch receptors of the motor circuit, read from the body as it is now.
        public void Stretch(float dt, in MotorOrder order)
        {
            var toBend = _toBack * _posture.Spacing * Last;
            var settle = 1f - Mathf.Exp(-dt / RateSeconds);
            for (var i = 1; i < Last; i++)
            {
                var bend = _posture.Curvature(i) * toBend;
                _bendRate[i] += ((bend - _bend[i]) / dt - _bendRate[i]) * settle;
                _bend[i] = bend;
                _felt[i] = bend + RateWeight * _bendRate[i];
            }

            _felt[0] = _felt[1];
            _felt[Last] = _felt[Last - 1];

            _turn = Mathf.Lerp(_turn, Mean(_bend, NeckFrom, 0.4f), 1f - Mathf.Exp(-dt));
            if (order.Forwards) SwingHead(dt, order);
            else SwingTail(dt, order);
            Drive(dt, order);
        }

        private void SwingHead(float dt, in MotorOrder order)
        {
            _tailUsed = 0f;
            if (_backedSeconds > 0f)
            {
                // Backing has just ended: the longer it lasted, the more of a turn follows, as far as the order allows.
                _turnLeft = TurnSeconds * order.Turn * Mathf.InverseLerp(TurnAfterBacking, WholeTurnAfterBacking, _backedSeconds);
                _backedSeconds = 0f;
                if (_turnLeft > 0f)
                {
                    _headSide = -1f;
                    _headDwell = 0f;
                }
            }

            if (_turnLeft > 0f) _turnLeft -= dt * order.Tempo;
            else Swing(ref _headSide, ref _headDwell, Mean(_felt, NeckFrom, NeckTo), HeadSwitch * (1f - order.Steer), HeadPlateau, dt * order.Tempo);
        }

        private void SwingTail(float dt, in MotorOrder order)
        {
            _backedSeconds += dt;
            _turnLeft = 0f;
            var tail = Mean(_felt, TailFrom, TailTo);
            _tailUsed = Mathf.Lerp(_tailUsed, tail, 1f - Mathf.Exp(-dt / TailHeldSeconds));
            Swing(ref _tailSide, ref _tailDwell, tail - _tailUsed, TailSwitch, TailPlateau, dt * order.Tempo);
        }

        // The currents of the stretch receptors into the motor neurons. Those of the direction that does not lead get none.
        private void Drive(float dt, in MotorOrder order)
        {
            var forwards = order.Forwards;
            var used = 1f - Mathf.Exp(-dt / AdaptSeconds);
            Plateau(_headUnits, forwards ? _headSide * order.Vigour : 0f);
            Plateau(_rearUnits, forwards ? 0f : _tailSide * order.Vigour);
            for (var i = 0; i < _forwardUnits.Length; i++)
            {
                var unit = _forwardUnits[i];
                var ahead = Adapted(Felt(unit.Field - OwnHalf - ReachAhead, unit.Field - OwnHalf), ref _forwardUsed[i], used);
                _network.SetDrive(unit.Cell, forwards ? order.Hold + ForwardCurrent * order.Vigour * unit.Answer(ahead) : 0f);
            }

            for (var i = 0; i < _backwardUnits.Length; i++)
            {
                var unit = _backwardUnits[i];
                var behind = Adapted(Felt(unit.Field + OwnHalf, unit.Field + OwnHalf + ReachBehind), ref _backwardUsed[i], used);
                _network.SetDrive(unit.Cell, forwards ? 0f : BackwardCurrent * order.Vigour * unit.Answer(behind));
            }
        }

        private void Plateau(MotorUnit[] units, float side)
        {
            foreach (var unit in units) _network.SetDrive(unit.Cell, unit.Side * unit.Share * PlateauCurrent * side);
        }

        // A stretch receptor answers a bend that lasts less and less, down to a share of its first answer.
        private float Adapted(float felt, ref float used, float blend)
        {
            used += (felt - used) * blend;
            return felt - (1f - HeldShare) * used;
        }

        // One side is driven until the bend it makes is felt past the threshold, or the plateau runs out.
        private static void Swing(ref float side, ref float dwell, float felt, float bend, float longest, float dt)
        {
            dwell += dt;
            if (side * felt < bend && dwell < longest) return;
            side = -side;
            dwell = 0f;
        }

        // The muscles of each row pull the joints beside them toward the bend their activity asks for.
        public void Contract(float dt, in MotorOrder order)
        {
            var blend = 1f - Mathf.Exp(-dt * order.Tempo / MuscleSeconds);
            var forwards = order.Forwards;
            var high = forwards ? _highForward : _highBackward;
            var low = forwards ? _lowForward : _lowBackward;
            var known = forwards ? _forwardSeconds += dt : _backwardSeconds += dt;
            var outward = 1f - Mathf.Exp(-dt / OutwardSeconds);
            var inward = 1f - Mathf.Exp(-dt / Mathf.Clamp(known, OutwardSeconds, InwardSeconds));
            for (var r = 0; r < Rows; r++)
            {
                var difference = CellGroups.MeanActivity(_network, _rowDorsal[r]) - CellGroups.MeanActivity(_network, _rowVentral[r]);
                high[r] += (difference - high[r]) * (difference > high[r] ? outward : inward);
                low[r] += (difference - low[r]) * (difference < low[r] ? outward : inward);
                var asked = (difference - 0.5f * (high[r] + low[r])) / Mathf.Max(0.5f * (high[r] - low[r]), LeastPull);
                _pull[r] += (Mathf.Clamp(asked, -1f, 1f) - _pull[r]) * blend;
            }

            var rest = _posture.Rest;
            var firmness = _posture.Firmness;
            var spacing = _posture.Spacing;
            // The body as long as it is now: a larva is driven like an adult, at its own size.
            var length = spacing * Last;
            var perJoint = _toBack * MuscleCurvature / length * spacing;
            // Stiffness against the drag of the ground, which is 1 for a millimetre of body (WormContact).
            var stiffness = BendingRate * length * length * length * length * order.Tempo / spacing;
            for (var joint = 1; joint < Last; joint++)
            {
                var along = Mathf.InverseLerp(MusclesFrom, MusclesTo, (float)joint / Last);
                if (along <= 0f || along >= 1f)
                {
                    rest[joint] = 0f;
                    firmness[joint] = stiffness * PassiveShare;
                    continue;
                }

                var x = Mathf.Clamp(along * Rows - 0.5f, 0f, Rows - 1f);
                var row = Mathf.Min((int)x, Rows - 2);
                rest[joint] = perJoint * Mathf.Lerp(1f, LastRowStrength, along) * Mathf.Lerp(_pull[row], _pull[row + 1], x - row);
                firmness[joint] = stiffness;
            }
        }

        // What is felt of the bend over a stretch of the body, as far as there is body there.
        private float Felt(float from, float to) => Mean(_felt, Mathf.Clamp(from, MusclesFrom, MusclesTo), Mathf.Clamp(to, MusclesFrom, MusclesTo));

        private static float Mean(float[] values, float from, float to)
        {
            var first = Mathf.Clamp(Mathf.RoundToInt(from * Last), 1, Last - 1);
            var last = Mathf.Clamp(Mathf.RoundToInt(to * Last), first, Last - 1);
            var sum = 0f;
            for (var i = first; i <= last; i++) sum += values[i];
            return sum / (last - first + 1);
        }

        private static int[] Join(int[] a, int[] b)
        {
            var joined = new int[a.Length + b.Length];
            a.CopyTo(joined, 0);
            b.CopyTo(joined, a.Length);
            return joined;
        }

        private readonly struct MotorUnit
        {
            public MotorUnit(int cell, float side, float field, float share)
            {
                Cell = cell;
                Side = side;
                Field = field;
                Share = share;
            }

            public int Cell { get; }

            public float Side { get; }

            public float Field { get; }

            public float Share { get; }

            // What its stretch receptor makes of a bend, -1..1 of its share of the current.
            public float Answer(float felt) => Share * Mathf.Clamp(felt * Side / FullStretch, -1f, 1f);
        }
    }
}
