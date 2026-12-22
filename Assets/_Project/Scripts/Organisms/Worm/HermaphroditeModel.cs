using System;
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
    // and stops again when she is mated (Leighton et al. 2014). An egg hatches 13 hours after it was fertilised; a larva
    // has none of this yet, and begins with her own sperm at its last moult.
    internal sealed class HermaphroditeModel : WormModel, IMate, IPairable
    {
        private const float Clearance = 0.02f;
        private const float DaySeconds = 86400f;
        private const int OwnSperm = 300;
        // Sperm a male leaves in a mating: with it her brood can reach about a thousand (Ward & Carrel 1979); how many
        // one mating leaves is set to that.
        private const int MatingSperm = 700;
        private const float OvulationSeconds = 600f;
        // From her last moult to her first oocyte, s: the young adult, before any egg.
        private static readonly float FirstOocyteSeconds = (WormLife.FullHours - WormLife.AdultHours) * 3600f;
        private const int UterusHolds = 15;
        private const int UterusAtEase = 9;
        // What every egg beyond those the uterus holds at ease adds to the drive of the vulval muscles, in the units of
        // the activity of the neurons, and the share of it that is left off food.
        private const float EggStretch = 0.03f;
        private const float OffFoodShare = 0.3f;
        // Drive at which the vulva opens, how fast the vulval muscles follow their drive, s, and the least time between two
        // eggs, s. The neurons alone, by their noise, reach 0.14, and with a full uterus off food 0.2; on food the eggs of
        // a full one bring it past 0.25 as often as she makes a new one.
        private const float VulvaOpens = 0.25f;
        private const float VulvaSeconds = 0.4f;
        private const float BetweenEggs = 5f;
        // Days since her last fertilised egg from which she gives off the volatile pheromone, and at which she gives off
        // all of it; its amount is in units of its own, one a second, since its molecules are not known.
        private const float CallFromDays = 2f;
        private const float CallFullDays = 3f;
        private const float CallRelease = 1f;
        // How far around her the eggs of a day let pass are put, mm: she lays where she feeds, and does not go far there;
        // and how far from the glass at least.
        private const float BroodReach = 3f;
        private const float GlassMargin = 0.5f;

        private readonly IEggGround _nest;
        private readonly IOdorRelease _air;
        private readonly IHabitatLayout _layout;
        private readonly int[] _layers;
        // The eggs in the uterus, oldest first: how long ago each was fertilised, s, and whether by a male.
        private readonly float[] _eggAge = new float[UterusHolds];
        private readonly bool[] _eggSired = new bool[UterusHolds];
        private readonly int _brood;
        private readonly System.Random _scatter;
        private int _ownSperm = OwnSperm - UterusAtEase;
        private int _maleSperm;
        private int _uterus = UterusAtEase;
        private int _laid;
        private float _ovulation;
        // Set down full-grown she is a young adult with her first nine eggs: an hour and a half past her first oocyte.
        // Days added up a frame at a time.
        private double _adultSeconds = FirstOocyteSeconds + UterusAtEase * OvulationSeconds;
        private double _sinceFertilised;
        private float _vulva;
        private float _sinceLaid;

        public HermaphroditeModel(WormFlesh flesh, INeuralNetwork network, WormHabitat habitat, SpeciesDefinition species, int seed)
            : base(flesh, network, habitat, species, seed)
        {
            _nest = habitat.Nest;
            _air = habitat.Air;
            _layout = habitat.Layout;
            _layers = CellGroups.Named(network.Connectome, "HSNL", "HSNR", "VC4", "VC5");
            AddChannel(new NeuralChannel("Egg-laying neurons", "HSN, VC4, VC5", NeuralChannelKind.Motor, _layers));
            _brood = seed;
            _scatter = new System.Random(seed + 7);
            if (IsAdult)
            {
                for (var egg = 0; egg < _uterus; egg++) _eggAge[egg] = (_uterus - egg) * OvulationSeconds;
            }
            else
            {
                _ownSperm = 0;
                _uterus = 0;
                _adultSeconds = 0.0;
            }
        }

        public bool IsMated { get; private set; }

        public bool HasVulva => IsAdult;

        public bool Pairs => IsAdult;

        private float AdultDays => (float)(_adultSeconds / DaySeconds);

        public override int Eggs => _uterus;

        // Males know an adult hermaphrodite by her cuticle; a larva does not carry the cue.
        public override float CuticleCue => IsAdult ? 1f : 0f;

        public override string Condition
        {
            get
            {
                if (!IsAdult) return LarvalState;
                var sperm = _ownSperm + _maleSperm;
                var text = $"adult for {AdultDays:0.#} d, {(sperm > 0 ? sperm + " sperm" : "no sperm left")}{(IsMated ? ", mated" : string.Empty)}, {_uterus} eggs held, {_laid} laid";
                return Calling > 0f ? text + ", calling males" : text;
            }
        }

        // How much of the volatile pheromone she gives off, 0..1.
        private float Calling => _ownSperm + _maleSperm > 0 ? 0f : Mathf.InverseLerp(CallFromDays, CallFullDays, (float)(_sinceFertilised / DaySeconds));

        // A young adult gives off ascr#3, the most potent part of the blend that draws males, at about 2.2 fmol an hour
        // (55 fmol from 25 worm-hours; Kaplan et al. 2011).
        protected override float AscarosideRelease => IsAdult ? 0.61f : 0f;

        protected override bool AgesAsAdult => true;

        // Her ASK answers less than his: in the laboratory strain the high activity of NPR-1 damps it (Macosko et al. 2009).
        protected override float AskShare => 0.1f;

        // The B-type neurons move her command balance by 0.028 per pA.
        protected override float ForwardHoldCurrent => 0.45f;

        protected override float SearchRest => -0.016f;

        protected override float SearchWeight => 0.25f;

        protected override float Pace => 1f;

        protected override float AdlShare => 1f;

        public void Inseminate()
        {
            IsMated = true;
            _maleSperm += MatingSperm;
        }

        // Her life a number of days on: sperm used as she would have used it, the eggs she had already laid that much
        // older, and those she held and those of the days laid about where she is now, each as old as it would be. She
        // keeps the youngest, as many as she holds at ease.
        protected override void AgeAdult(float days)
        {
            var seconds = days * DaySeconds;
            _nest.Age(_brood, seconds);
            for (var egg = 0; egg < _uterus; egg++) _eggAge[egg] += seconds;
            // Only the part of those days after her first oocyte gives eggs.
            var fertile = Mathf.Clamp((float)(_adultSeconds + seconds - FirstOocyteSeconds), 0f, seconds);
            var made = Mathf.Min(_ownSperm + _maleSperm, Mathf.FloorToInt(fertile / OvulationSeconds));
            for (var egg = 0; egg < made; egg++)
            {
                while (_uterus >= UterusAtEase) LayAbout();
                Fertilise(fertile - egg * OvulationSeconds);
            }

            while (_uterus > 0 && _eggAge[0] > UterusHolds * OvulationSeconds) LayAbout();
            _adultSeconds += seconds;
            _sinceFertilised = made > 0 ? fertile - (made - 1) * OvulationSeconds : _sinceFertilised + seconds;
        }

        // At her last moult she has made her sperm and turns to making oocytes.
        protected override void ComeOfAge()
        {
            _ownSperm = OwnSperm;
            _maleSperm = 0;
            _uterus = 0;
            _adultSeconds = 0.0;
            _sinceFertilised = 0.0;
            _ovulation = 0f;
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
            if (!IsAdult) return;
            var lived = dt * Tempo;
            _adultSeconds += lived;
            _sinceFertilised += lived;
            for (var egg = 0; egg < _uterus; egg++) _eggAge[egg] += lived;
            if (_adultSeconds >= FirstOocyteSeconds && _ownSperm + _maleSperm > 0 && _uterus < UterusHolds)
            {
                _ovulation += lived;
                if (_ovulation >= OvulationSeconds)
                {
                    _ovulation -= OvulationSeconds;
                    Fertilise(0f);
                    _sinceFertilised = 0.0;
                }
            }

            var stretch = EggStretch * Mathf.Max(0, _uterus - UterusAtEase) * (OnFood ? 1f : OffFoodShare);
            _vulva = Mathf.Lerp(_vulva, CellGroups.MeanActivity(Network, _layers) + stretch, 1f - Mathf.Exp(-dt / VulvaSeconds));
            _sinceLaid += dt;
            if (_uterus > 0 && _vulva > VulvaOpens && _sinceLaid > BetweenEggs)
            {
                VulvaAt(out var opening, out var outward, out var node);
                Lay(opening + outward * 0.02f, Frame.Nodes[node + 1] - Frame.Nodes[node]);
                _sinceLaid = 0f;
            }

            var calling = Calling;
            if (calling > 0f) _air.Release(Odorant.SexPheromone, Frame.Centre, CallRelease * calling * dt);
        }

        // One more egg in the uterus, fertilised so long ago, s; his sperm is used before her own.
        private void Fertilise(float age)
        {
            var sired = _maleSperm > 0;
            if (sired) _maleSperm--;
            else _ownSperm--;
            _eggAge[_uterus] = age;
            _eggSired[_uterus] = sired;
            _uterus++;
        }

        // The oldest egg she holds goes first.
        private void Lay(Vector3 place, Vector3 along)
        {
            _nest.Lay(place, along, _eggAge[0], _eggSired[0], _brood);
            _uterus--;
            for (var egg = 0; egg < _uterus; egg++)
            {
                _eggAge[egg] = _eggAge[egg + 1];
                _eggSired[egg] = _eggSired[egg + 1];
            }

            _laid++;
        }

        private void LayAbout()
        {
            var angle = (float)(_scatter.NextDouble() * 2.0 * Math.PI);
            var reach = BroodReach * Mathf.Sqrt((float)_scatter.NextDouble());
            var turn = (float)(_scatter.NextDouble() * 2.0 * Math.PI);
            var place = Frame.Centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * reach;
            var glass = _layout.Interior;
            place.x = Mathf.Clamp(place.x, glass.min.x + GlassMargin, glass.max.x - GlassMargin);
            place.z = Mathf.Clamp(place.z, glass.min.z + GlassMargin, glass.max.z - GlassMargin);
            Lay(place, new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)));
        }
    }
}
