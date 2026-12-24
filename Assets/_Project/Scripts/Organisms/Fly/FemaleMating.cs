using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // What mating is to the female. Her brain decides: a virgin's uterus keeps the ascending SAG neurons firing, which
    // through pC1 hold the descending neurons vpoDN ready, and the male's song adds to them through vpoEN; when vpoDN
    // fires enough she opens her vaginal plates and a male who tries is let in (Feng et al. 2014; Wang K. et al. 2021).
    // Sex peptide silences SAG after mating, and in this connectome that leaves vpoDN too weak, song or no song: she no
    // longer opens.
    // Written into her brain: the state of the uterus, into SAG; the song she hears, into vpoEN, the auditory neurons
    // that are tuned to the song of her species and excite vpoDN (Wang K. et al. 2021); and an egg ready to be laid, into
    // oviEN, the neurons that excite the descending neurons of egg laying (Wang F. et al. 2020a). What tells her brain of
    // an egg is not known. The song also reaches the hearing cells of her antennae like any sound, but in this network
    // they leave vpoEN silent: neither what tunes it nor the electrical synapses of those cells are in it.
    // Read from it: vpoDN; oviDN, whose firing bends the abdomen, puts the ovipositor into soft food and lays the egg
    // (Wang F. et al. 2020a; Cury & Axel 2023); and DNp13, which pushes the ovipositor out at a male who sings, in a
    // virgin as in a mated female, until she opens (Wang F. et al. 2020b; Mezzera et al. 2020).
    internal sealed class FemaleMating : IFlyCourtship, IFlyMate
    {
        // A virgin's SAG, Hz. Nominal: the rate at which pC1 and vpoDN of this network answer as they do in the animal.
        private const float VirginHz = 40f;
        // Pulse song drives vpoEN at this rate, sine song at a share of it (assumed: which features vpoEN answers is
        // published as tuning curves, not as rates). The two are told apart by their carrier. In full from the loudness of
        // a male who sings at the end of her abdomen, 4 mm from her antennae, as these feel it; not at all beyond 6 mm.
        private const float SongHz = 80f;
        private const float SineShare = 0.4f;
        private const float PulseAbove = 185f;
        private const float SungBehind = 0.23f;
        // From what rate of vpoDN the plates open, taken over forty seconds: a female goes by the song of the last tens of
        // seconds (Clemens et al. 2015). A virgin's vpoDN fires at 14 Hz, and at up to 27 Hz with a male singing at her; a
        // mated female's not at all, and at 10 Hz with the song. So a virgin opens to a male who has sung to her for a
        // while and to no other, and a mated female to none.
        private const float OpenHz = 18.5f;
        private const float OpenSeconds = 40f;
        // What she goes by begins at a virgin's rate without song, as if no male had sung to her yet.
        private const float UnsungHz = 14f;
        private const float ExtrudeHz = 10f;
        private const float EggHz = 60f;
        private const float LayHz = 3f;
        // She lays an egg every twenty minutes once mated and a few a day as a virgin; the first comes ten minutes after
        // mating. Set here: about seventy eggs a day.
        private const float MatedEggSeconds = 1200f;
        private const float VirginEggSeconds = 28800f;
        private const float FirstEggSeconds = 600f;
        // Bending, pushing the ovipositor in and laying take six seconds (Cury & Axel 2023: up to nine).
        private const float LaySeconds = 6f;
        private const float LayCurl = 38f;
        // A virgin pauses for a male who courts her: one of the two parts of her receptivity, the other being the opening
        // of the plates, and the work of neurons of the abdominal ganglion, which his song alone does not set off
        // (Bussell et al. 2014). Here: for a male who sings with his head this near her body, mm at the measured size.
        private const float PauseReach = 1.6f;
        // She accepts no other male for a week (Liu & Kubli 2003).
        private const float MatedSeconds = 604800f;
        // She lays where the ground under the end of her abdomen is soft and sweet: fruit and the soil its juice has soaked,
        // not bare soil or stone.
        private const float SoftEnough = 0.5f;
        private const float SweetEnough = 5f;

        private readonly INeuralNetwork _network;
        private readonly IFlyCompany _company;
        private readonly IEnvironmentProbe _probe;
        private readonly IFlyEggGround _eggs;
        private readonly int[] _virgin, _accept, _extrude, _lay, _egg, _song;
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly System.Random _dice;
        private IFlyBody _self;
        private IFlyPose _pose;
        private IFlyBody _male;
        private float _sinceMating, _untilEgg, _laying, _wings, _tip, _acceptance = UnsungHz;
        private int _laid;
        private bool _mated, _eggReady, _placed, _courted;

        public FemaleMating(INeuralNetwork network, IFlyCompany company, IEnvironmentProbe probe, IFlyEggGround eggs, int seed)
        {
            _network = network;
            _company = company;
            _probe = probe;
            _eggs = eggs;
            _dice = new System.Random(seed);
            var c = network.Connectome;
            _virgin = CellGroups.OfType(c, "AN_SMP_2");
            _accept = CellGroups.OfType(c, "DNp37");
            _extrude = CellGroups.OfType(c, "DNp13");
            _lay = CellGroups.OfType(c, "oviDNa_a", "oviDNa_b", "oviDNb");
            _egg = CellGroups.OfType(c, "SMP550");
            _song = CellGroups.OfType(c, "vpoEN");
            var state = CellGroups.OfType(c, "pC1a", "pC1b", "pC1c", "pC1d", "pC1e");
            network.Watch(_virgin);
            network.Watch(_accept);
            network.Watch(_extrude);
            network.Watch(_lay);
            network.Watch(state);
            _untilEgg = VirginEggSeconds * (0.2f + 0.8f * (float)_dice.NextDouble());
            _channels.Add(new NeuralChannel("SAG", "virgin uterus", NeuralChannelKind.Sensory, _virgin));
            _channels.Add(new NeuralChannel("vpoEN", "the male's song", NeuralChannelKind.Sensory, _song));
            _channels.Add(new NeuralChannel("pC1", "receptivity", NeuralChannelKind.Central, state));
            _channels.Add(new NeuralChannel("vpoDN", "vaginal plate opening", NeuralChannelKind.Motor, _accept));
            _channels.Add(new NeuralChannel("oviDN", "egg laying", NeuralChannelKind.Motor, _lay));
            _channels.Add(new NeuralChannel("DNp13", "ovipositor extrusion", NeuralChannelKind.Motor, _extrude));
        }

        public FlySex Sex => FlySex.Female;

        public IFlyMate Mate => this;

        public IFlyBody Partner => _male;

        public float Song => 0f;

        public bool SongPulsed => false;

        public string Behaviour { get; private set; }

        public string Condition { get; private set; } = "virgin";

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public int Readings => 2;

        public bool Open { get; private set; }

        public void Bind(IFlyBody self, IFlyPose pose)
        {
            _self = self;
            _pose = pose;
            _company.Join(self);
        }

        public void Sense(float seconds)
        {
            if (_mated)
            {
                _sinceMating += seconds;
                if (_sinceMating > MatedSeconds)
                {
                    _mated = false;
                    Describe();
                }
            }

            _untilEgg -= seconds;
            if (_untilEgg <= 0f) _eggReady = true;
            var loudness = _company.SongAt(_pose.Position + _pose.Rotation * _pose.Anatomy.BrainOffset, _self, out var carrier);
            _network.SetDrive(_song, SongHz * Mathf.Clamp01(FlyCompany.Heard(loudness) / SungBehind) * (carrier > PulseAbove ? 1f : SineShare));
            _courted = !_mated && _male == null && Courted();
            _network.SetDrive(_virgin, _mated ? 0f : VirginHz);
            _network.SetDrive(_egg, _eggReady ? EggHz : 0f);
        }

        // She stands while the egg goes in (Cury & Axel 2023).
        public bool Still => _laying > 0f;

        public bool Pausing => _courted;

        public void Act(float seconds, ref FlyBearing bearing)
        {
            _acceptance += (CellGroups.MeanOutput(_network, _accept) - _acceptance) * (1f - Mathf.Exp(-seconds / OpenSeconds));
            Open = _acceptance > OpenHz;
            // A male between her wings holds them apart.
            _wings = Mathf.MoveTowards(_wings, _male != null ? FlyCoupling.WingsApart : 0f, seconds * 2f);
            bearing.LeftWing = bearing.RightWing = _wings;
            if (_male != null && !ReferenceEquals(_male.Partner, _self)) _male = null;

            // The ovipositor comes out at a male who sings and goes back in when she opens to him (Mezzera et al. 2020).
            var extruding = _male == null && !Open && CellGroups.MeanOutput(_network, _extrude) > ExtrudeHz;
            LayEggs(seconds);
            var pushing = _laying > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(_laying)) : 0f;
            _tip = Mathf.MoveTowards(_tip, Mathf.Max(extruding ? 1f : 0f, pushing), seconds * 4f);
            bearing.Tip = _tip;
            bearing.Curl = LayCurl * pushing;
            Behaviour = _male != null ? "Copulating" : _laying > 0f ? "Laying an egg" : extruding ? "Ovipositor out" : null;
        }

        public bool Take(IFlyBody male)
        {
            if (!Open || _male != null || !_self.Grounded) return false;
            _male = male;
            return true;
        }

        public void Release(bool inseminated)
        {
            _male = null;
            if (!inseminated) return;
            // Mated, she is closed at once, not when the song has faded from her memory.
            _acceptance = 0f;
            _mated = true;
            _sinceMating = 0f;
            Describe();
            _untilEgg = Mathf.Min(_untilEgg, FirstEggSeconds * (0.8f + 0.4f * (float)_dice.NextDouble()));
        }

        public bool TryHeld(out Pose body, Vector3[] feet)
        {
            body = default;
            return false;
        }

        public float Hears(Vector3 point, out float carrier) => _company.SongAt(point, _self, out carrier);

        public void Report(SensorReading[] readings, int first)
        {
            readings[first] = new SensorReading("Acceptance (vpoDN)", _acceptance, "Hz", Mathf.Clamp01(_acceptance / (2f * OpenHz)));
            readings[first + 1] = new SensorReading("Egg ready", _eggReady ? 1f : 0f, string.Empty, _eggReady ? 1f : 0f);
        }

        public void Leave()
        {
            _male = null;
            _company.Leave(_self);
        }

        // Whether a male sings with his head at her body.
        private bool Courted()
        {
            var head = _pose.Position + _pose.Rotation * (Vector3.forward * (0.95f * _pose.Anatomy.Size));
            var along = _pose.Position + _pose.Rotation * _pose.Anatomy.Tail - head;
            var reach = PauseReach * _pose.Anatomy.Size;
            var flies = _company.Flies;
            for (var i = 0; i < flies.Count; i++)
            {
                var other = flies[i];
                if (other.Sex != FlySex.Male || other.Song <= 0f) continue;
                var his = other.Position + other.Rotation * (Vector3.forward * (0.95f * other.Anatomy.Size));
                var nearest = head + along * Mathf.Clamp01(Vector3.Dot(his - head, along) / along.sqrMagnitude);
                if ((nearest - his).sqrMagnitude < reach * reach) return true;
            }

            return false;
        }

        private void Describe()
        {
            var eggs = _laid == 0 ? string.Empty : _laid == 1 ? ", 1 egg laid" : $", {_laid} eggs laid";
            Condition = (_mated ? "mated" : "virgin") + eggs;
        }

        // oviDN fires, an egg is ready and the end of her abdomen is over food: she bends, pushes the ovipositor in and
        // leaves the egg there.
        private void LayEggs(float seconds)
        {
            var tail = _pose.Position + _pose.Rotation * _pose.Anatomy.Tail;
            if (_laying <= 0f)
            {
                if (!_eggReady || _male != null || !_self.Grounded || CellGroups.MeanOutput(_network, _lay) < LayHz) return;
                var ground = _probe.Taste(tail - _pose.Rotation * Vector3.up * (0.3f * _pose.Anatomy.Size));
                if (ground.Hardness > SoftEnough || ground.Sugar < SweetEnough) return;
                _placed = false;
            }

            _laying += seconds / LaySeconds;
            if (_laying >= 0.5f && !_placed)
            {
                _placed = true;
                _eggs.Lay(tail, _pose.Rotation * Vector3.forward, _mated);
                _laid++;
                _eggReady = false;
                Describe();
                _untilEgg = (_mated ? MatedEggSeconds : VirginEggSeconds) * (0.7f + 0.6f * (float)_dice.NextDouble());
            }

            if (_laying >= 1f || !_self.Grounded) _laying = 0f;
        }
    }
}
