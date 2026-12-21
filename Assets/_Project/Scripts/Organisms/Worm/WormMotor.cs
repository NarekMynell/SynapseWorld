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
    //   these cells have no plateau of their own here). The B-type neurons of the cord feel the bend a fifth of a body
    //   ahead of the muscles they end on and are excited by a bend to their own side (Wen et al. 2012). Going backward
    //   the same holds from the tail forward for the A type, which oscillates by itself in the animal (Gao et al. 2018).
    //   Muscle. Each of the 24 rows pulls by the difference between its dorsal and ventral cells, through whatever the
    //   connectome puts between the motor neurons and them: excitation from the A, B and head motor neurons, and the
    //   cross-inhibition of the D type. The two sides of the reconstruction are not in balance (11 VB against 7 DB, 13 VD
    //   against 6 DD, every synapse alike), and what balances them in the animal is not known: a row's pull is counted
    //   from its own average over the last seconds, kept apart for crawling forward and backward.
    internal sealed class WormMotor : IWormMotor
    {
        private const int Last = WormAnatomy.Segments;
        private const int NodeCount = WormAnatomy.Nodes;
        private const int Rows = WormAnatomy.MuscleRows;
        // The bend the muscles of one side ask for, the bend at which the head's drive changes sides, and the weight of
        // the rate of bending in what is felt, s (Ji et al. 2021).
        private const float MuscleCurvature = 6f;
        private const float SwitchBend = 3.5f;
        private const float RateWeight = 0.046f;
        private const float RateSeconds = 0.03f;
        // The longest one side stays driven when the bend it asks for cannot be reached, s: a plateau ends by itself.
        private const float LongestDwell = 2.5f;
        // Current into a motor neuron at a full answer of its stretch receptor, pA.
        private const float StretchCurrent = 8f;
        // Current into a motor neuron of the head while its side is the driven one, pA: a plateau, far above a graded answer.
        private const float HeadCurrent = 20f;
        // The stretch of body ahead of its muscles whose bend a motor neuron of the cord feels: 200 um in a worm of 1 mm.
        private const float StretchReach = 0.12f;
        // The bend ahead at which that answer is full, as a share of the bend that switches the head.
        private const float FollowFull = 0.3f;
        private const float MuscleSeconds = 0.15f;
        // Difference in activity between the dorsal and ventral cells of a row at which the row pulls with all its strength.
        private const float FullPull = 0.025f;
        // Over how long the tone of a row is averaged, s, and how fast that average forms when the worm has just begun.
        private const float ToneSeconds = 10f;
        private const float FirstToneSeconds = 0.5f;
        // Stiffness of a joint held by working muscle against the drag of the ground across a millimetre of body, mm^4/s
        // for a body of 1 mm. It sets how fast a bend can grow against the ground, and with that how often the head swings.
        private const float BendingRate = 5e-4f;
        // The stretch of neck whose bend switches the head, the stretch of tail that does so going backward, and from
        // where on the A-type neurons count as the tail's, as shares of the body.
        private const float NeckFrom = 0.03f;
        private const float NeckTo = 0.25f;
        private const float RearFrom = 0.78f;
        private const float RearTo = 0.92f;
        private const float SharpTurn = 3f;
        // Half the stretch of body that the muscles of one motor neuron bend, as a share of the body.
        private const float OwnHalf = 0.08f;
        // The muscle cells grow smaller toward the tail: how strongly the last row bends the body, against the first.
        private const float RearStrength = 0.7f;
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
        private readonly float[] _toneForward = new float[Rows];
        private readonly float[] _toneBackward = new float[Rows];
        private float _forwardSeconds, _backwardSeconds;
        private readonly float[] _bend = new float[NodeCount];
        private readonly float[] _bendRate = new float[NodeCount];
        private readonly float[] _felt = new float[NodeCount];
        private readonly INeuralNetwork _network;
        private readonly IWormPosture _posture;
        private readonly float _length;
        // Which way a bend toward the back turns the joints, as the animal lies.
        private readonly float _toBack;
        private readonly MotorUnit[] _headUnits, _forwardUnits, _backwardUnits;
        // What each stretch receptor of the cord has got used to.
        private readonly float[] _forwardUsed, _backwardUsed;
        private float _headSide = 1f;
        private float _tailSide = 1f;
        private float _headDwell, _tailDwell;
        private float _turn;

        public WormMotor(INeuralNetwork network, WormNeurons cells, IWormPosture posture, float length, float belly)
        {
            _network = network;
            _posture = posture;
            _length = length;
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

            _headUnits = Units(connectome, rowOf, sideOf, cells.HeadDorsal, cells.HeadVentral);
            _forwardUnits = Units(connectome, rowOf, sideOf, Join(cells.NeckDorsal, cells.DorsalB), Join(cells.NeckVentral, cells.VentralB));
            _backwardUnits = Units(connectome, rowOf, sideOf, cells.DorsalA, cells.VentralA);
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
            var toBend = _toBack * _length;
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

            var neck = Mean(_felt, NeckFrom, NeckTo);
            var rear = Mean(_felt, RearFrom, RearTo);
            _turn = Mathf.Lerp(_turn, Mean(_bend, NeckFrom, 0.4f), 1f - Mathf.Exp(-dt));

            var vigour = order.Vigour;
            var forwards = order.Forwards;
            if (forwards) Swing(ref _headSide, ref _headDwell, neck, dt * order.Tempo);
            else Swing(ref _tailSide, ref _tailDwell, rear, dt * order.Tempo);

            var head = forwards ? _headSide * HeadCurrent * vigour : 0f;
            for (var i = 0; i < _headUnits.Length; i++) _network.SetDrive(_headUnits[i].Cell, _headUnits[i].Side * _headUnits[i].Share * head);

            var full = SwitchBend * FollowFull;
            var used = 1f - Mathf.Exp(-dt / AdaptSeconds);
            for (var i = 0; i < _forwardUnits.Length; i++)
            {
                var unit = _forwardUnits[i];
                var ahead = Adapted(Felt(unit.Field - OwnHalf - StretchReach, unit.Field - OwnHalf), ref _forwardUsed[i], used) * unit.Side / full;
                _network.SetDrive(unit.Cell, forwards ? order.Hold + StretchCurrent * vigour * unit.Share * Mathf.Clamp(ahead, -1f, 1f) : 0f);
            }

            var tail = forwards ? 0f : _tailSide * HeadCurrent * vigour;
            for (var i = 0; i < _backwardUnits.Length; i++)
            {
                var unit = _backwardUnits[i];
                if (unit.Field >= RearFrom)
                {
                    _network.SetDrive(unit.Cell, unit.Side * unit.Share * tail);
                    continue;
                }

                var behind = Adapted(Felt(unit.Field + OwnHalf, unit.Field + OwnHalf + StretchReach), ref _backwardUsed[i], used) * unit.Side / full;
                _network.SetDrive(unit.Cell, forwards ? 0f : StretchCurrent * vigour * unit.Share * Mathf.Clamp(behind, -1f, 1f));
            }
        }

        // A stretch receptor answers a bend that lasts less and less, down to a share of its first answer.
        private float Adapted(float felt, ref float used, float blend)
        {
            used += (felt - used) * blend;
            return felt - (1f - HeldShare) * used;
        }

        // One side is driven until the bend it makes is felt past the threshold, or the plateau runs out.
        private static void Swing(ref float side, ref float dwell, float felt, float dt)
        {
            dwell += dt;
            if (side * felt < SwitchBend && dwell < LongestDwell) return;
            side = -side;
            dwell = 0f;
        }

        // The muscles of each row pull the joints beside them toward the bend their activity asks for.
        public void Contract(float dt, in MotorOrder order)
        {
            var blend = 1f - Mathf.Exp(-dt * order.Tempo / MuscleSeconds);
            var forwards = order.Forwards;
            var tone = forwards ? _toneForward : _toneBackward;
            var known = forwards ? _forwardSeconds += dt : _backwardSeconds += dt;
            var settle = 1f - Mathf.Exp(-dt / Mathf.Clamp(known, FirstToneSeconds, ToneSeconds));
            for (var r = 0; r < Rows; r++)
            {
                var difference = CellGroups.MeanActivity(_network, _rowDorsal[r]) - CellGroups.MeanActivity(_network, _rowVentral[r]);
                tone[r] += (difference - tone[r]) * settle;
                _pull[r] += (Mathf.Clamp((difference - tone[r]) / FullPull, -1f, 1f) - _pull[r]) * blend;
            }

            var rest = _posture.Rest;
            var firmness = _posture.Firmness;
            var spacing = _posture.Spacing;
            var perJoint = _toBack * MuscleCurvature / _length * spacing;
            // Stiffness against the drag of the ground, which is 1 for a millimetre of body (WormContact).
            var stiffness = BendingRate * _length * _length * _length * _length * order.Tempo / spacing;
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
                rest[joint] = perJoint * Mathf.Lerp(1f, RearStrength, along) * Mathf.Lerp(_pull[row], _pull[row + 1], x - row);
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
        }
    }
}
