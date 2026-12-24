using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The male's courtship (Bastock & Manning 1955): he turns to a fly he sees, taps it, and if it tastes of a female
    // follows her with one wing out, singing, licks, bends his abdomen under and mounts when she lets him.
    // Written into his brain: what his eyes see of another fly that moves, into the small-object cells LC10a of each side
    // (Ribeiro et al. 2018) and into LC9, the visual projection neurons that reach DNp09, the descending neuron of
    // walking toward an object, without which a male does not pursue a female (Bidaye et al. 2020; what LC9 answers is
    // not established, and it is given the same as LC10a here); what his forelegs taste of its cuticle, into the taste
    // cells of the legs (Thistle et al. 2012).
    // Read from it: the song neurons pIP10 and pMP2 (von Philipsborn et al. 2011; Shiozaki et al. 2024) and aSP22, which
    // brings out the proboscis, bends the abdomen and lifts the forelegs at rising rates (McKellar et al. 2019). Turning
    // to her is the steering of the walk, by DNa02 as ever.
    //
    // One link is not left to the network. Tapping a female activates P1 in the animal, tapping a male does not
    // (Clowney et al. 2015; Kallman et al. 2015). P1 itself does not stay active, but it sets off a persistent state
    // in which what he senses of a female goes on arousing him (Hoopfer et al. 2015; Jung et al. 2020), and a male in
    // that state courts a fly he only sees (Kohatsu & Yamamoto 2015). With synapses of one size the taste path of this
    // connectome inhibits P1 ten times more than it excites it (docs/science.md), and P1 stays silent. So both are kept
    // here: the state, and the arousal that is written into P1 as its firing; song and the rest follow from P1 through
    // the network.
    internal sealed class MaleCourtship : IFlyCourtship
    {
        // How far a fly is seen, mm, and the length of a fly of the measured size.
        private const float SightReach = 40f;
        private const float BodyLength = 2.6f;
        // A standing fly turns only for a steering command of 120 degrees a second, 24 Hz between the two DNa02: with P1
        // active, LC10a of one eye gives that from about 140 Hz (17 to 20 Hz at 130, 31 to 38 at 160, 55 to 59 at 240). At
        // 160 a male did not turn to a female who stood off to his side and a little above him, and sang where he was.
        // Arousal raises the gain of these cells (Hindmarsh Sten et al. 2021): a male who is not aroused has this share of
        // it, set here. With all of it males sang to each other 8 % of the time, by what they saw alone.
        private const float SeenHz = 200f;
        private const float CalmShare = 0.4f;
        // With P1 active the forward neurons fall silent unless LC9 is driven hard: at 50 Hz they give 21 Hz together.
        private const float PursuedHz = 100f;
        // A fly nearer than this fills the eye and is no small thing to walk to any more; from the second on it is, mm at
        // the measured size.
        private const float TooNear = 1.0f;
        private const float NearEnough = 2.0f;
        // How far along the abdomen the place lies that he looks at.
        private const float Rear = 0.6f;
        // These cells answer what moves across the eye: in full from so many degrees a second and for a while after, and
        // less, not nothing, for a fly that stands: its legs, wings and mouth are never quite still. At 0.6 a male did
        // not turn to a female that stood beside him, and stood singing with his side to her.
        private const float StillSeen = 0.8f;
        // LC9 is given a fly only within so many degrees of straight ahead, in full within half of that.
        private const float AheadDegrees = 80f;
        private const float MovingDegrees = 15f;
        private const float MovedSeconds = 1.5f;
        // The forelegs touch a body that comes this near the underside of his head, mm at the measured size.
        private const float ForelegReach = 0.75f;
        private const float TasteHz = 100f;
        // Arousal comes over three seconds of tapping, taps adding up (Clowney et al. 2015), and is taken down in half a
        // second by the taste of a male. The state it sets off outlasts the taste by a minute and a half (its length is
        // set here); in it arousal follows what he sees of a fly within a few seconds, up or down. So he goes on courting
        // a female who walks ahead of him, falls silent when she is gone, and takes it up again if she comes back in time.
        private const float RiseSeconds = 3f;
        private const float FallSeconds = 0.5f;
        private const float LastsSeconds = 90f;
        private const float SightSeconds = 4f;
        private const float ArousedHz = 25f;
        // What is left of the drive to mate after a copulation, and how slowly it comes back (Zhang et al. 2016).
        private const float DriveLeft = 0.6f;
        private const float DriveBackSeconds = 172800f;
        private const float SongOnHz = 30f;
        private const float SongOffHz = 18f;
        // pMP2 fires only in pulse song (Shiozaki et al. 2024).
        private const float PulseHz = 10f;
        // Carriers of pulse and sine song, Hz (Arthur et al. 2013; Clemens et al. 2018).
        private const float PulseCarrier = 220f;
        private const float SineCarrier = 150f;
        // The wing goes out on the side he turns to, where she is (Ribeiro et al. 2018), not all the way to the side.
        private const float SteerHz = 4f;
        private const float WingOut = 0.82f;
        private const float WingSeconds = 0.12f;
        // Rates of aSP22 from which the three acts come, lowest first, taken over a second: beside a female it fires at 1 to
        // 6 Hz here. It does so whenever P1 does, wherever she is; in the animal it fires when she is close. So the acts
        // are carried out only on a fly that stands within twice the reach of the forelegs.
        private const float LickHz = 3f;
        private const float BendHz = 4.5f;
        private const float LiftHz = 6f;
        private const float EngageSeconds = 1f;
        private const float AttemptCurl = 75f;
        // Copulation lasts 23 minutes (Crickmore & Vosshall 2013), a tenth more or less; sperm has gone over after 7
        // (Thornquist et al. 2020).
        private const float CopulationSeconds = 1380f;
        private const float SpermSeconds = 420f;

        private readonly INeuralNetwork _network;
        private readonly IFlyCompany _company;
        private readonly int[] _seeLeft, _seeRight, _pursueLeft, _pursueRight, _aroused, _sing, _pulse, _engage, _turnLeft, _turnRight;
        private readonly Dictionary<IFlyBody, Sight> _sights = new Dictionary<IFlyBody, Sight>();
        private readonly int[][] _tasteFemale = new int[FlyAnatomy.Legs][];
        private readonly int[][] _tasteMale = new int[FlyAnatomy.Legs][];
        private readonly FlySex?[] _touched = new FlySex?[FlyAnatomy.Legs];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly float _copulationLength;
        private IFlyBody _self;
        private IFlyPose _pose;
        private float _arousal, _state, _drive = 1f, _wing, _leftOut, _rightOut, _lick, _bend, _lift, _copulated, _engaged;
        private int _matings;
        private bool _singing, _tapping, _close;

        public MaleCourtship(INeuralNetwork network, IFlyCompany company, int seed)
        {
            _network = network;
            _company = company;
            var c = network.Connectome;
            _seeLeft = CellGroups.OrEmpty(c, "vpn.LC10a.L");
            _seeRight = CellGroups.OrEmpty(c, "vpn.LC10a.R");
            _pursueLeft = CellGroups.OrEmpty(c, "vpn.LC9.L");
            _pursueRight = CellGroups.OrEmpty(c, "vpn.LC9.R");
            _aroused = Both(c, "court.P1");
            _sing = Both(c, "dn.pIP10");
            _pulse = Both(c, "dn.pMP2");
            _engage = Both(c, "dn.aSP22");
            _turnLeft = CellGroups.OrEmpty(c, "dn.DNa02.L");
            _turnRight = CellGroups.OrEmpty(c, "dn.DNa02.R");
            var all = new List<int>();
            for (var leg = 0; leg < FlyAnatomy.Legs; leg++)
            {
                var name = (leg < 3 ? "L" : "R") + (leg % 3 + 1);
                _tasteFemale[leg] = CellGroups.OrEmpty(c, "grn.cuticle.female." + name);
                _tasteMale[leg] = CellGroups.OrEmpty(c, "grn.cuticle.male." + name);
                all.AddRange(_tasteFemale[leg]);
                all.AddRange(_tasteMale[leg]);
            }

            network.Watch(_aroused);
            _copulationLength = CopulationSeconds * (0.9f + 0.2f * (float)new System.Random(seed).NextDouble());
            _channels.Add(new NeuralChannel("Small-object detectors", "LC10a, both eyes", NeuralChannelKind.Sensory, Concat(_seeLeft, _seeRight)));
            _channels.Add(new NeuralChannel("Cuticle taste of the legs", "ppk25 and ppk23 cells", NeuralChannelKind.Sensory, all.ToArray()));
            _channels.Add(new NeuralChannel("P1", "pC1 cluster, courtship arousal", NeuralChannelKind.Central, _aroused));
            _channels.Add(new NeuralChannel("Song DNs", "pIP10, pMP2", NeuralChannelKind.Motor, Concat(_sing, _pulse)));
            _channels.Add(new NeuralChannel("aSP22", "licking, abdomen bending, foreleg lifting", NeuralChannelKind.Motor, _engage));
        }

        public FlySex Sex => FlySex.Male;

        public IFlyMate Mate => null;

        public IFlyBody Partner { get; private set; }

        public float Song { get; private set; }

        public bool SongPulsed { get; private set; }

        public string Behaviour { get; private set; }

        public string Condition { get; private set; } = string.Empty;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public int Readings => 2;

        public void Bind(IFlyBody self, IFlyPose pose)
        {
            _self = self;
            _pose = pose;
            _company.Join(self);
        }

        public void Sense(float seconds)
        {
            float left = 0f, right = 0f, aheadLeft = 0f, aheadRight = 0f;
            _close = false;
            System.Array.Clear(_touched, 0, _touched.Length);
            // Flies that are gone are forgotten.
            if (_sights.Count > _company.Flies.Count) _sights.Clear();
            var size = _pose.Anatomy.Size;
            var toBody = Quaternion.Inverse(_pose.Rotation);
            var eyes = _pose.Position + _pose.Rotation * _pose.Anatomy.BrainOffset;
            var legs = _pose.Position + _pose.Rotation * (new Vector3(0f, -0.25f, 0.95f) * size);
            var flies = _company.Flies;
            for (var i = 0; i < flies.Count; i++)
            {
                var other = flies[i];
                if (ReferenceEquals(other, _self)) continue;
                if (ReferenceEquals(other, Partner))
                {
                    // On her, all six feet hold her or stand beside her.
                    for (var leg = 0; leg < FlyAnatomy.Legs; leg++) if (leg % 3 != 2) _touched[leg] = other.Sex;
                    continue;
                }

                // What he looks at and walks to is the abdomen of the other fly, the end he courts.
                var to = toBody * (other.Position + other.Rotation * (other.Anatomy.Tail * Rear) - eyes);
                var distance = to.magnitude;
                if (distance < SightReach && distance > 1e-3f)
                {
                    // What stands above or below him is seen by as much as lies in the plane he turns and walks in.
                    var level = Mathf.Sqrt(Mathf.Max(0f, 1f - to.y * to.y / (distance * distance)));
                    var seen = Tuned(2f * Mathf.Atan(0.5f * BodyLength * other.Anatomy.Size / distance) * Mathf.Rad2Deg) * level * Moving(other, to / distance, seconds);
                    var azimuth = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    right = Mathf.Max(right, seen * Field(azimuth));
                    left = Mathf.Max(left, seen * Field(-azimuth));
                    // What drives walking toward a thing answers it only where walking forward leads to it.
                    var ahead = (1f - Mathf.InverseLerp(AheadDegrees * 0.5f, AheadDegrees, Mathf.Abs(azimuth))) * Mathf.InverseLerp(TooNear * size, NearEnough * size, distance);
                    aheadRight = Mathf.Max(aheadRight, seen * ahead * Field(azimuth));
                    aheadLeft = Mathf.Max(aheadLeft, seen * ahead * Field(-azimuth));
                }

                if (!other.Grounded || !_self.Grounded) continue;
                _close |= Reaches(legs, other, 2f * ForelegReach * size);
                if (!Reaches(legs, other, ForelegReach * size)) continue;
                var side = (toBody * (other.Position - legs)).x;
                if (side < 0.3f * size) _touched[0] = other.Sex;
                if (side > -0.3f * size) _touched[3] = other.Sex;
            }

            var paired = Partner != null;
            var gain = SeenHz * Mathf.Lerp(CalmShare, 1f, _arousal);
            _network.SetDrive(_seeLeft, paired ? 0f : gain * left);
            _network.SetDrive(_seeRight, paired ? 0f : gain * right);
            _network.SetDrive(_pursueLeft, paired ? 0f : PursuedHz * aheadLeft);
            _network.SetDrive(_pursueRight, paired ? 0f : PursuedHz * aheadRight);
            bool female = false, male = false;
            for (var leg = 0; leg < FlyAnatomy.Legs; leg++)
            {
                _network.SetDrive(_tasteFemale[leg], _touched[leg] == FlySex.Female ? TasteHz : 0f);
                _network.SetDrive(_tasteMale[leg], _touched[leg] == FlySex.Male ? TasteHz : 0f);
                female |= _touched[leg] == FlySex.Female;
                male |= _touched[leg] == FlySex.Male;
            }

            _tapping = (female || male) && !paired;
            if (female)
            {
                _arousal += (1f - _arousal) * (1f - Mathf.Exp(-seconds / RiseSeconds));
                _state = Mathf.Max(_state, _arousal);
            }
            else
            {
                _arousal += (Mathf.Max(left, right) * _state - _arousal) * (1f - Mathf.Exp(-seconds / SightSeconds));
            }

            if (male)
            {
                _arousal *= Mathf.Exp(-seconds / FallSeconds);
                _state *= Mathf.Exp(-seconds / FallSeconds);
            }

            _state *= Mathf.Exp(-seconds / LastsSeconds);
            // Mounted, he is silent.
            if (paired) _arousal = _state = 0f;
            _drive += (1f - _drive) * (1f - Mathf.Exp(-seconds / DriveBackSeconds));
            _network.SetDrive(_aroused, ArousedHz * _arousal * _drive);
        }

        public bool Still => false;

        public bool Pausing => false;

        public void Act(float seconds, ref FlyBearing bearing)
        {
            if (Partner != null)
            {
                Copulate(seconds, ref bearing);
                return;
            }

            var song = CellGroups.MeanOutput(_network, _sing);
            _singing = _self.Grounded && (song > SongOnHz || _singing && song > SongOffHz);
            var steer = CellGroups.MeanOutput(_network, _turnRight) - CellGroups.MeanOutput(_network, _turnLeft);
            if (_singing && (Mathf.Abs(steer) > SteerHz || _wing == 0f)) _wing = steer < 0f ? -1f : 1f;
            _leftOut = Mathf.MoveTowards(_leftOut, _singing && _wing < 0f ? 1f : 0f, seconds / WingSeconds);
            _rightOut = Mathf.MoveTowards(_rightOut, _singing && _wing > 0f ? 1f : 0f, seconds / WingSeconds);
            bearing.LeftWing = WingOut * _leftOut;
            bearing.RightWing = WingOut * _rightOut;
            bearing.Song = _singing ? 1f : 0f;
            SongPulsed = _singing && CellGroups.MeanOutput(_network, _pulse) > PulseHz;
            Song = !_singing ? 0f : SongPulsed ? PulseCarrier : SineCarrier;

            _engaged += (CellGroups.MeanOutput(_network, _engage) - _engaged) * (1f - Mathf.Exp(-seconds / EngageSeconds));
            var engage = _close ? _engaged : 0f;
            _lick = Mathf.MoveTowards(_lick, engage > LickHz ? 1f : 0f, seconds * 6f);
            _bend = Mathf.MoveTowards(_bend, engage > BendHz ? 1f : 0f, seconds * 4f);
            // A foreleg is on her when it taps, whatever aSP22 does.
            _lift = Mathf.MoveTowards(_lift, engage > LiftHz || _tapping ? 1f : 0f, seconds * 8f);
            bearing.Lick = _lick;
            bearing.Curl = AttemptCurl * _bend;
            bearing.Reaching = _lift;
            if (_bend > 0.9f) Mount();
            Behaviour = Partner != null ? "Copulating" : _bend > 0.5f ? "Attempting copulation" : _singing ? SongPulsed ? "Courting, pulse song" : "Courting, sine song"
                : _lick > 0.5f ? "Licking" : _tapping ? "Tapping" : null;
        }

        public bool TryHeld(out Pose body, Vector3[] feet)
        {
            body = default;
            if (Partner == null) return false;
            body = FlyCoupling.Mounted(Partner, _pose.Anatomy, feet);
            return true;
        }

        public float Hears(Vector3 point, out float carrier) => _company.SongAt(point, _self, out carrier);

        public void Report(SensorReading[] readings, int first)
        {
            readings[first] = new SensorReading("Courtship arousal", _arousal * 100f, "%", _arousal);
            readings[first + 1] = new SensorReading("Mating drive", _drive * 100f, "%", _drive);
        }

        public void Leave()
        {
            _sights.Clear();
            if (Partner != null) Part();
            _company.Leave(_self);
        }

        // With his abdomen bent under, behind a female who lets him in.
        private void Mount()
        {
            var flies = _company.Flies;
            for (var i = 0; i < flies.Count; i++)
            {
                var other = flies[i];
                if (other.Mate == null || !other.Grounded || !FlyCoupling.InReach(_self, other) || !other.Mate.Take(_self)) continue;
                Partner = other;
                _copulated = 0f;
                _singing = false;
                Song = 0f;
                return;
            }
        }

        private void Copulate(float seconds, ref FlyBearing bearing)
        {
            _copulated += seconds;
            _leftOut = _rightOut = _lick = _lift = 0f;
            _bend = 1f;
            bearing.LeftWing = bearing.RightWing = bearing.Song = bearing.Lick = bearing.Reaching = 0f;
            bearing.Curl = FlyCoupling.Curl;
            Behaviour = "Copulating";
            // It ends when he lets go, or when she is gone from under him or takes to the air.
            if (_copulated >= _copulationLength || !ReferenceEquals(Partner.Partner, _self) || !Partner.Grounded) Part();
        }

        private void Part()
        {
            var inseminated = _copulated >= SpermSeconds;
            if (ReferenceEquals(Partner.Partner, _self)) Partner.Mate.Release(inseminated);
            Partner = null;
            _bend = 0f;
            Behaviour = null;
            if (!inseminated) return;
            _matings++;
            _drive *= DriveLeft;
            Condition = _matings == 1 ? "mated once" : $"mated {_matings} times";
        }

        // How much a fly has moved across his eyes of late, by his turning or its going, 0..1.
        private float Moving(IFlyBody other, Vector3 direction, float seconds)
        {
            _sights.TryGetValue(other, out var sight);
            var turned = sight.Seen ? Vector3.Angle(sight.Direction, direction) / Mathf.Max(seconds, 1e-4f) : 0f;
            var moving = Mathf.Max(sight.Moving * Mathf.Exp(-seconds / MovedSeconds), Mathf.Clamp01(turned / MovingDegrees));
            _sights[other] = new Sight { Direction = direction, Moving = moving, Seen = true };
            return Mathf.Lerp(StillSeen, 1f, moving);
        }

        // A fly's length seen under 5.5 degrees or more is seen in full, under 2.5 not at all. The eye has a facet every 5
        // degrees or so: the length of a fly covers one of them at 30 mm and two at 15 mm. With 12 and 3 degrees a male
        // sang to a female who stood 20 mm from him and did not go to her, and with 8 he lost one who walked 25 mm ahead.
        private static float Tuned(float degrees) => Mathf.InverseLerp(2.5f, 5.5f, degrees);

        // The field of one eye, by the angle toward its own side: all of its side, fading over the last 30 degrees to the
        // rear, and 15 degrees across the middle, where both eyes see.
        private static float Field(float toSide) => toSide < 0f ? Mathf.InverseLerp(-15f, 0f, toSide) : 1f - Mathf.InverseLerp(150f, 180f, toSide);

        // Whether a body, from head to tail, comes within reach of a place.
        private static bool Reaches(Vector3 from, IFlyBody other, float reach)
        {
            var head = other.Position + other.Rotation * (Vector3.forward * (0.95f * other.Anatomy.Size));
            var along = other.Position + other.Rotation * other.Anatomy.Tail - head;
            var nearest = head + along * Mathf.Clamp01(Vector3.Dot(from - head, along) / along.sqrMagnitude);
            reach += other.Anatomy.BodyGirth;
            return (nearest - from).sqrMagnitude < reach * reach;
        }

        private struct Sight
        {
            public Vector3 Direction;
            public float Moving;
            public bool Seen;
        }

        private static int[] Both(IConnectome c, string group) => Concat(CellGroups.OrEmpty(c, group + ".L"), CellGroups.OrEmpty(c, group + ".R"));

        private static int[] Concat(int[] a, int[] b)
        {
            var all = new int[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }
    }
}
