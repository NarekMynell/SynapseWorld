using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // What mating is to the female. Her brain decides: a virgin's uterus keeps the ascending SAG neurons firing, which
    // through pC1 hold the descending neurons vpoDN ready, and the male's song adds to them; when vpoDN fires she opens
    // her vaginal plates and a male who tries is let in (Feng et al. 2014; Wang K. et al. 2021). Sex peptide silences
    // SAG after mating, and in this connectome that alone leaves vpoDN silent: she no longer opens.
    // Written into her brain: the state of the uterus, into SAG, and an egg ready to be laid, into oviEN, the neurons
    // that excite the descending neurons of egg laying (Wang F. et al. 2020a). What tells her brain of an egg is not known.
    // Read from it: vpoDN; oviDN, whose firing bends the abdomen, puts the ovipositor into soft food and lays the egg
    // (Wang F. et al. 2020a; Cury & Axel 2023); and DNp13, which pushes the ovipositor out at a male (Wang F. et al. 2020b).
    internal sealed class FemaleMating : IFlyCourtship, IFlyMate
    {
        // A virgin's SAG, Hz. Nominal: the rate at which pC1 and vpoDN of this network answer as they do in the animal.
        private const float VirginHz = 40f;
        // From what rate of vpoDN, taken over two seconds, the plates open. Taken so, a virgin's vpoDN fires at 14 Hz in the
        // running simulator, between 12.8 and 15.6 Hz for four fifths of the time, and a mated female's not at all. The
        // song of a male does not raise it in this network, so the rate is set where she is open half of the time.
        private const float OpenHz = 14.2f;
        private const float OpenSeconds = 2f;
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
        private readonly int[] _virgin, _accept, _extrude, _lay, _egg;
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly System.Random _dice;
        private IFlyBody _self;
        private IFlyPose _pose;
        private IFlyBody _male;
        private float _sinceMating, _untilEgg, _laying, _wings, _tip, _acceptance;
        private int _laid;
        private bool _mated, _eggReady, _placed;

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
            var state = CellGroups.OfType(c, "pC1a", "pC1b", "pC1c", "pC1d", "pC1e");
            network.Watch(_virgin);
            network.Watch(_accept);
            network.Watch(_extrude);
            network.Watch(_lay);
            network.Watch(state);
            _untilEgg = VirginEggSeconds * (0.2f + 0.8f * (float)_dice.NextDouble());
            _channels.Add(new NeuralChannel("SAG", "virgin uterus", NeuralChannelKind.Sensory, _virgin));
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
            _network.SetDrive(_virgin, _mated ? 0f : VirginHz);
            _network.SetDrive(_egg, _eggReady ? EggHz : 0f);
        }

        // She stands while the egg goes in (Cury & Axel 2023).
        public bool Still => _laying > 0f;

        public void Act(float seconds, ref FlyBearing bearing)
        {
            _acceptance += (CellGroups.MeanOutput(_network, _accept) - _acceptance) * (1f - Mathf.Exp(-seconds / OpenSeconds));
            Open = _acceptance > OpenHz;
            // A male between her wings holds them apart.
            _wings = Mathf.MoveTowards(_wings, _male != null ? FlyCoupling.WingsApart : 0f, seconds * 2f);
            bearing.LeftWing = bearing.RightWing = _wings;
            if (_male != null && !ReferenceEquals(_male.Partner, _self)) _male = null;

            var extruding = _male == null && CellGroups.MeanOutput(_network, _extrude) > ExtrudeHz;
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
