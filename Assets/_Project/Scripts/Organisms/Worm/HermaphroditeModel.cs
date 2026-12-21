using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // The hermaphrodite: the shared body and nervous system, the vulva a male looks for, the cue on her cuticle he knows
    // her by and the ascarosides she leaves on the ground.
    // Reproduction, at 20 C. She makes about 300 sperm before she turns to making oocytes (Ward & Carrel 1979) and uses
    // one for each egg, a male's before her own once she has mated; her own are gone on the third day of adulthood
    // (Leighton et al. 2014), which is one oocyte fertilised every ten minutes. Fertilised eggs wait in the uterus. The
    // vulval muscles are driven by the HSN neurons and by VC4 and VC5, and eggs that pile up drive them too, whatever
    // the HSNs do (Collins et al. 2016); the muscles themselves are not in her reconstruction, so their drive is the
    // activity of those neurons with the stretch of the uterus added. When it is strong enough the vulva opens and an
    // egg is laid: nothing here decides when. Off food she holds her eggs back. Two to three
    // days after her last egg was fertilised she begins to give off the volatile pheromone that draws males from afar,
    // and stops again when she is mated (Leighton et al. 2014).
    internal sealed class HermaphroditeModel : WormModel, IMate, IPairable, IAged
    {
        private const float Clearance = 0.02f;
        private const float DaySeconds = 86400f;
        private const int OwnSperm = 300;
        // Sperm a male leaves in a mating: with it her brood can reach about a thousand (Ward & Carrel 1979); how many
        // one mating leaves is set to that.
        private const int MatingSperm = 700;
        private const float OvulationSeconds = 600f;
        private const int UterusHolds = 15;
        private const int UterusAtEase = 9;
        // What every egg beyond those the uterus holds at ease adds to the drive of the vulval muscles, in the units of
        // the activity of the neurons, and the share of it that is left off food.
        private const float EggStretch = 0.03f;
        private const float OffFoodShare = 0.3f;
        // Drive at which the vulva opens (the neurons alone, by their noise, reach 0.24), how fast the vulval muscles
        // follow their drive, s, and the least time between two eggs, s.
        private const float VulvaOpens = 0.32f;
        private const float VulvaSeconds = 0.4f;
        private const float BetweenEggs = 5f;
        // Days since her last fertilised egg from which she gives off the volatile pheromone, and at which she gives off
        // all of it; its amount is in units of its own, one a second, since its molecules are not known.
        private const float CallFromDays = 2f;
        private const float CallFullDays = 3f;
        private const float CallRelease = 1f;

        private readonly IEggGround _nest;
        private readonly IOdorRelease _air;
        private readonly int[] _layers;
        private int _ownSperm = OwnSperm - UterusAtEase;
        private int _maleSperm;
        private int _uterus = UterusAtEase;
        private int _laid;
        private float _ovulation;
        private float _adultSeconds = 0.25f * DaySeconds;
        private float _sinceFertilised;
        private float _vulva;
        private float _sinceLaid;

        public HermaphroditeModel(WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
            : base(flesh, network, habitat, species, seed)
        {
            _nest = habitat.Nest;
            _air = habitat.Air;
            _layers = CellGroups.Named(network.Connectome, "HSNL", "HSNR", "VC4", "VC5");
            AddChannel(new NeuralChannel("Egg-laying neurons", "HSN, VC4, VC5", NeuralChannelKind.Motor, _layers));
        }

        public bool IsMated { get; private set; }

        public float AdultDays => _adultSeconds / DaySeconds;

        public override int Eggs => _uterus;

        public override float CuticleCue => 1f;

        public override string Condition
        {
            get
            {
                var sperm = _ownSperm + _maleSperm;
                var text = $"adult for {AdultDays:0.#} d, {(sperm > 0 ? sperm + " sperm" : "no sperm left")}{(IsMated ? ", mated" : string.Empty)}, {_uterus} eggs held, {_laid} laid";
                return Calling > 0f ? text + ", calling males" : text;
            }
        }

        // How much of the volatile pheromone she gives off, 0..1.
        private float Calling => _ownSperm + _maleSperm > 0 ? 0f : Mathf.InverseLerp(CallFromDays, CallFullDays, _sinceFertilised / DaySeconds);

        // A young adult gives off ascr#3, the most potent part of the blend that draws males, at about 2.2 fmol an hour
        // (55 fmol from 25 worm-hours; Kaplan et al. 2011).
        protected override float AscarosideRelease => 0.61f;

        // Her ASK answers less than his: in the laboratory strain the high activity of NPR-1 damps it (Macosko et al. 2009).
        protected override float AskShare => 0.3f;

        protected override float AdlShare => 1f;

        public void Inseminate()
        {
            IsMated = true;
            _maleSperm += MatingSperm;
        }

        // Her life a number of days on, without the eggs of those days: sperm used as she would have used it.
        public void Age(float days)
        {
            var seconds = days * DaySeconds;
            var eggs = Mathf.Min(_ownSperm + _maleSperm, Mathf.FloorToInt(seconds / OvulationSeconds));
            Spend(eggs);
            _laid += eggs;
            _adultSeconds += seconds;
            _sinceFertilised = _ownSperm + _maleSperm > 0 ? 0f : _sinceFertilised + seconds - eggs * OvulationSeconds;
        }

        public void VulvaAt(out Vector3 opening, out Vector3 outward, out int node)
        {
            var frame = Frame;
            var at = WormAnatomy.Vulva * WormAnatomy.Segments;
            node = Mathf.Min((int)at, WormAnatomy.Segments - 1);
            var along = at - node;
            var centre = Vector3.Lerp(frame.Nodes[node], frame.Nodes[node + 1], along);
            var way = frame.Nodes[node + 1] - frame.Nodes[node];
            // The belly is to the left of the way to the tail when Belly is positive.
            outward = new Vector3(-way.z, 0f, way.x).normalized * Belly;
            opening = centre + outward * Mathf.Lerp(frame.Radii[node], frame.Radii[node + 1], along);
        }

        // He is put alongside, as in a mating assay, with his tail on her neck.
        public (Vector3 Position, Vector3 Heading) PlaceFor(SpeciesDefinition mate, bool otherFlank)
        {
            const int neck = WormAnatomy.Segments / 5;
            var axis = Posture.AxisAt(neck);
            var frame = Frame;
            var tail = frame.Nodes[neck] + Vector3.Cross(Vector3.up, axis) * ((frame.Radii[neck] + Clearance) * (otherFlank ? -1f : 1f));
            return (tail + axis * mate.BodyLength, axis);
        }

        protected override void ActMore(float dt)
        {
            var lived = dt * Tempo;
            _adultSeconds += lived;
            _sinceFertilised += lived;
            if (_ownSperm + _maleSperm > 0 && _uterus < UterusHolds)
            {
                _ovulation += lived;
                if (_ovulation >= OvulationSeconds)
                {
                    _ovulation -= OvulationSeconds;
                    Spend(1);
                    _uterus++;
                    _sinceFertilised = 0f;
                }
            }

            var stretch = EggStretch * Mathf.Max(0, _uterus - UterusAtEase) * (OnFood ? 1f : OffFoodShare);
            _vulva = Mathf.Lerp(_vulva, CellGroups.MeanActivity(Network, _layers) + stretch, 1f - Mathf.Exp(-dt / VulvaSeconds));
            _sinceLaid += dt;
            if (_uterus > 0 && _vulva > VulvaOpens && _sinceLaid > BetweenEggs)
            {
                _uterus--;
                _laid++;
                _sinceLaid = 0f;
                VulvaAt(out var opening, out var outward, out var node);
                _nest.Lay(opening + outward * 0.02f, Frame.Nodes[node + 1] - Frame.Nodes[node]);
            }

            var calling = Calling;
            if (calling > 0f) _air.Release(Odorant.SexPheromone, Frame.Centre, CallRelease * calling * dt);
        }

        private void Spend(int sperm)
        {
            var his = Mathf.Min(sperm, _maleSperm);
            _maleSperm -= his;
            _ownSperm = Mathf.Max(0, _ownSperm - (sperm - his));
        }
    }
}
