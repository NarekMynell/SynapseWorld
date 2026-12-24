using System.Collections.Generic;
using NUnit.Framework;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // The two sexes of the fly toward each other: what each writes into its brain of the other, and what it does when
    // its neurons fire. The brain here is a board of single cells whose rates the test sets.
    public sealed class FlyCourtshipTests
    {
        private const float Step = 0.02f;

        private static readonly string[] MaleCells =
        {
            "vpn.LC10a.L", "vpn.LC10a.R", "vpn.LC9.L", "vpn.LC9.R", "court.P1.L", "court.P1.R", "dn.pIP10.L", "dn.pIP10.R", "dn.pMP2.L", "dn.pMP2.R",
            "dn.aSP22.L", "dn.aSP22.R", "dn.DNa02.L", "dn.DNa02.R",
            "grn.cuticle.female.L1", "grn.cuticle.female.L2", "grn.cuticle.female.L3", "grn.cuticle.female.R1", "grn.cuticle.female.R2", "grn.cuticle.female.R3",
            "grn.cuticle.male.L1", "grn.cuticle.male.L2", "grn.cuticle.male.L3", "grn.cuticle.male.R1", "grn.cuticle.male.R2", "grn.cuticle.male.R3",
        };

        private static readonly string[] FemaleCells = { "AN_SMP_2", "DNp37", "DNp13", "oviDNa_a", "SMP550", "pC1a", "vpoEN" };

        // One cell to a name, which is its type and a group of its own.
        private sealed class Board : INeuralNetwork, IConnectome, ICellTable
        {
            private readonly string[] _names;
            private readonly Dictionary<string, int[]> _groups = new Dictionary<string, int[]>();
            private readonly float[] _drive, _rate;

            public Board(string[] names)
            {
                _names = names;
                _drive = new float[names.Length];
                _rate = new float[names.Length];
                for (var cell = 0; cell < names.Length; cell++) _groups[names[cell]] = new[] { cell };
            }

            public float Drive(string name) => _drive[_groups[name][0]];

            public void Fire(string name, float hz) => _rate[_groups[name][0]] = hz;

            public double Time => 0.0;

            public DriveUnit DriveUnit => DriveUnit.PoissonRateHz;

            public IConnectome Connectome => this;

            public ConnectomeMetadata Metadata => null;

            public ICellTable Cells => this;

            public ISynapseMatrix Chemical => null;

            public ISynapseMatrix GapJunctions => null;

            public IReadOnlyDictionary<string, int[]> Groups => _groups;

            public ulong[] ExternalIds => null;

            public CellMorphology Morphology => null;

            public int CellCount => _names.Length;

            public int Count => _names.Length;

            public string[] TypeNames => _names;

            public string[] Names => _names;

            public int[] TypeIndex => null;

            public CellClass[] Classes => null;

            public CellSide[] Sides => null;

            public Transmitter[] Transmitters => null;

            public float[] X => null;

            public float[] Y => null;

            public float[] Z => null;

            public void Advance(double seconds)
            {
            }

            public void SetDrive(int cell, float value) => _drive[cell] = value;

            public void SetDrive(int[] cells, float value)
            {
                foreach (var cell in cells) _drive[cell] = value;
            }

            public float Activity(int cell) => 0f;

            public float Output(int cell) => _rate[cell];

            public void Watch(int[] cells)
            {
            }

            public void SetStimulus(int cell, float strength)
            {
            }

            public void ClearStimuli()
            {
            }

            public void SetBackgroundLevel(float level)
            {
            }

            public int[] Group(string name) => _groups[name];

            public bool TryGroup(string name, out int[] members) => _groups.TryGetValue(name, out members);

            public string TypeOf(int cell) => _names[cell];

            public string DisplayName(int cell) => _names[cell];
        }

        private sealed class Body : IFlyBody, IFlyPose
        {
            public Body(FlySex sex, Vector3 position, float heading)
            {
                Sex = sex;
                Position = position;
                Rotation = Quaternion.Euler(0f, heading, 0f);
                Anatomy = new FlyAnatomy(sex == FlySex.Male ? 0.9f : 1f, sex == FlySex.Male);
            }

            public IFlyCourtship Courtship { get; set; }

            public float Sung { get; set; }

            public FlySex Sex { get; }

            public Vector3 Position { get; set; }

            public Quaternion Rotation { get; set; }

            public IFlyAnatomy Anatomy { get; }

            public bool Grounded { get; set; } = true;

            public float Song => Courtship != null ? Courtship.Song : Sung;

            public bool SongPulsed => Courtship != null && Courtship.SongPulsed;

            public IFlyMate Mate => Courtship?.Mate;

            public IFlyBody Partner => Courtship?.Partner;

            public IReadOnlyList<Vector3> Feet => System.Array.Empty<Vector3>();

            public FlyBearing Bearing => default;

            public bool Flying => !Grounded;

            public float Proboscis => 0f;

            public float Grooming => 0f;

            public float Time => 0f;
        }

        private sealed class Ground : IEnvironmentProbe, IFlyEggGround
        {
            public float Sugar { get; set; }

            public float Hardness { get; set; } = 0.9f;

            public int Count { get; private set; }

            public bool Fertilised { get; private set; }

            public EnvironmentSample Sample(Vector3 position) => default;

            public float Odor(Odorant odorant, Vector3 position) => 0f;

            public ContactTaste Taste(Vector3 position) => new ContactTaste(Sugar, 0f, 0f, 0f, 0f, 0f, 0.5f, Hardness);

            public float Ascaroside(Vector3 position) => 0f;

            public LightSample Light(Vector3 position) => default;

            public void Lay(Vector3 position, Vector3 along, bool fertilised)
            {
                Count++;
                Fertilised = fertilised;
            }
        }

        private sealed class He
        {
            public He(FlyCompany company, Vector3 position, float heading)
            {
                Brain = new Board(MaleCells);
                Body = new Body(FlySex.Male, position, heading);
                Court = new MaleCourtship(Brain, company, 3);
                Body.Courtship = Court;
                Court.Bind(Body, Body);
            }

            public Board Brain { get; }

            public Body Body { get; }

            public MaleCourtship Court { get; }

            public FlyBearing Bearing;

            public void Run(float seconds, float step = Step)
            {
                for (var t = 0f; t < seconds - 1e-4f; t += step)
                {
                    Court.Sense(step);
                    Court.Act(step, ref Bearing);
                }
            }

            public void Fire(string neuron, float hz)
            {
                Brain.Fire(neuron + ".L", hz);
                Brain.Fire(neuron + ".R", hz);
            }
        }

        private sealed class She
        {
            public She(FlyCompany company, Vector3 position, float heading)
            {
                Brain = new Board(FemaleCells);
                Ground = new Ground();
                Body = new Body(FlySex.Female, position, heading);
                Mating = new FemaleMating(Brain, company, Ground, Ground, 5);
                Body.Courtship = Mating;
                Mating.Bind(Body, Body);
            }

            public Board Brain { get; }

            public Ground Ground { get; }

            public Body Body { get; }

            public FemaleMating Mating { get; }

            public FlyBearing Bearing;

            public void Run(float seconds, float step = Step)
            {
                for (var t = 0f; t < seconds - 1e-4f; t += step)
                {
                    Mating.Sense(step);
                    Mating.Act(step, ref Bearing);
                }
            }
        }

        // He stands behind her, his head at the end of her abdomen, both facing the same way.
        private static readonly Vector3 Behind = new Vector3(0f, 0f, -2.97f);

        [Test]
        public void A_song_is_no_louder_nearer_than_two_millimetres_and_falls_with_the_cube_of_the_distance()
        {
            var company = new FlyCompany();
            var singer = new Body(FlySex.Male, Vector3.zero, 0f) { Sung = 220f };
            var silent = new Body(FlySex.Female, new Vector3(10f, 0f, 0f), 0f);
            company.Join(singer);
            company.Join(silent);

            var near = company.SongAt(new Vector3(0f, 0f, 1f), silent, out var carrier);
            var at2 = company.SongAt(new Vector3(0f, 0f, 2f), silent, out _);
            var at4 = company.SongAt(new Vector3(0f, 0f, 4f), silent, out _);

            Assert.AreEqual(220f, carrier);
            Assert.AreEqual(at2, near, 1e-6f);
            Assert.AreEqual(at2 / 8f, at4, 1e-6f);
            Assert.AreEqual(0f, company.SongAt(new Vector3(0f, 0f, 1f), singer, out _), "a singer does not hear his own song as another's");
            Assert.AreEqual(1, company.Sung.Count);
        }

        [Test]
        public void What_she_hears_of_a_song_is_written_into_her_song_neurons_pulse_song_in_full()
        {
            var company = new FlyCompany();
            var she = new She(company, Vector3.zero, 0f);
            var head = she.Body.Position + she.Body.Rotation * she.Body.Anatomy.BrainOffset;
            var singer = new Body(FlySex.Male, head + new Vector3(1.5f, 0f, 0f), 0f) { Sung = 220f };
            company.Join(singer);

            she.Run(Step);
            var pulse = she.Brain.Drive("vpoEN");
            singer.Sung = 150f;
            she.Run(Step);
            var sine = she.Brain.Drive("vpoEN");
            singer.Sung = 220f;
            singer.Position = head + new Vector3(5.2f, 0f, 0f);
            she.Run(Step);
            var further = she.Brain.Drive("vpoEN");
            singer.Position = head + new Vector3(12f, 0f, 0f);
            she.Run(Step);

            Assert.AreEqual(80f, pulse, 0.1f, "in full from a male close by");
            Assert.AreEqual(0.4f * pulse, sine, 0.1f);
            Assert.That(further, Is.InRange(1f, 0.5f * pulse));
            Assert.AreEqual(0f, she.Brain.Drive("vpoEN"), "too far to be heard");
        }

        [Test]
        public void A_virgin_pauses_for_a_male_who_sings_at_her_body_but_not_for_his_song_alone()
        {
            var company = new FlyCompany();
            var she = new She(company, Vector3.zero, 0f);
            var singer = new Body(FlySex.Male, Behind, 0f) { Sung = 220f };
            company.Join(singer);

            she.Run(Step);
            Assert.IsTrue(she.Mating.Pausing);

            singer.Sung = 0f;
            she.Run(Step);
            Assert.IsFalse(she.Mating.Pausing, "he does not sing");

            singer.Sung = 220f;
            singer.Position = Behind + new Vector3(0f, 0f, -3f);
            she.Run(Step);
            Assert.IsFalse(she.Mating.Pausing, "he sings from further off");

            singer.Position = Behind;
            she.Mating.Release(true);
            she.Run(Step);
            Assert.IsFalse(she.Mating.Pausing, "a mated female does not pause");
        }

        [Test]
        public void She_opens_to_no_male_without_song_and_after_tens_of_seconds_of_it()
        {
            var company = new FlyCompany();
            var she = new She(company, Vector3.zero, 0f);

            // A virgin's vpoDN without song, then with a male singing beside her (rates of the running simulator).
            she.Brain.Fire("DNp37", 14f);
            she.Run(120f, 0.1f);
            Assert.IsFalse(she.Mating.Open);
            she.Brain.Fire("DNp37", 27f);
            she.Run(10f, 0.1f);
            Assert.IsFalse(she.Mating.Open, "ten seconds of song are not enough");
            she.Run(30f, 0.1f);
            Assert.IsTrue(she.Mating.Open);

            // A mated female's with the song.
            she.Brain.Fire("DNp37", 10f);
            she.Run(120f, 0.1f);
            Assert.IsFalse(she.Mating.Open);
        }

        [Test]
        public void A_male_can_climb_on_only_from_her_hind_end()
        {
            var female = new Body(FlySex.Female, Vector3.zero, 0f);

            Assert.IsTrue(FlyCoupling.InReach(new Body(FlySex.Male, Behind, 0f), female), "behind her");
            Assert.IsTrue(FlyCoupling.InReach(new Body(FlySex.Male, new Vector3(1.6f, 0f, -1.5f), 270f), female), "at the side of her abdomen");
            Assert.IsFalse(FlyCoupling.InReach(new Body(FlySex.Male, new Vector3(0f, 0f, 3f), 180f), female), "before her head");
            Assert.IsFalse(FlyCoupling.InReach(new Body(FlySex.Male, new Vector3(1.6f, 0f, 0.2f), 270f), female), "beside her thorax");
            Assert.IsFalse(FlyCoupling.InReach(new Body(FlySex.Male, Behind, 180f), female), "behind her, turned away");
            Assert.IsFalse(FlyCoupling.InReach(new Body(FlySex.Male, new Vector3(0f, 0f, -5f), 0f), female), "too far behind");
        }

        [Test]
        public void Mounted_he_sits_on_her_back_behind_her_wings_head_up_and_holds_her_with_four_feet()
        {
            var female = new Body(FlySex.Female, new Vector3(3f, 5f, -2f), 40f);
            var male = new FlyAnatomy(0.9f, true);
            var feet = new Vector3[FlyAnatomy.Legs];

            var pose = FlyCoupling.Mounted(female, male, feet);

            var seat = Quaternion.Inverse(female.Rotation) * (pose.position - female.Position);
            Assert.AreEqual(0f, seat.x, 1e-4f);
            Assert.Greater(seat.y, 0.2f);
            Assert.Less(seat.z, -1.2f);
            Assert.Greater((Quaternion.Inverse(female.Rotation) * pose.rotation * Vector3.forward).y, 0.5f);
            for (var leg = 0; leg < FlyAnatomy.Legs; leg++)
            {
                var foot = Quaternion.Inverse(female.Rotation) * (feet[leg] - female.Position);
                Assert.AreEqual(leg < 3 ? -1f : 1f, Mathf.Sign(foot.x), "left feet on her left");
                if (leg % 3 == 2) Assert.AreEqual(-female.Anatomy.StandHeight, foot.y, 1e-4f, "hind feet on the ground");
                else Assert.Less(Mathf.Abs(foot.x), 0.7f, "front and middle feet on her abdomen");
            }
        }

        [Test]
        public void He_sees_a_fly_with_the_eye_of_its_side_and_none_behind_him()
        {
            var company = new FlyCompany();
            var he = new He(company, Vector3.zero, 0f);
            var she = new She(company, new Vector3(5f, 0f, 5f), 0f);

            he.Run(Step);

            var still = he.Brain.Drive("vpn.LC10a.R");
            Assert.Greater(still, 50f);
            Assert.AreEqual(0f, he.Brain.Drive("vpn.LC10a.L"));
            Assert.Greater(he.Brain.Drive("vpn.LC9.R"), 10f, "she is within what lies ahead");

            she.Body.Position += new Vector3(0.1f, 0f, 0f);
            he.Run(Step);
            Assert.Greater(he.Brain.Drive("vpn.LC10a.R"), still * 1.15f, "a fly that moves is seen in full");

            she.Body.Position = new Vector3(0f, 0f, -6f);
            he.Run(Step);
            Assert.AreEqual(0f, he.Brain.Drive("vpn.LC10a.R"), 0.1f);
            Assert.AreEqual(0f, he.Brain.Drive("vpn.LC10a.L"), 0.1f);
            Assert.AreEqual(0f, he.Brain.Drive("vpn.LC9.R"), 0.1f);
        }

        [Test]
        public void The_taste_of_a_female_arouses_him_and_that_of_a_male_ends_it()
        {
            var company = new FlyCompany();
            var he = new He(company, Behind, 0f);
            var she = new She(company, Vector3.zero, 0f);

            he.Run(3f);

            Assert.AreEqual(100f, he.Brain.Drive("grn.cuticle.female.L1"));
            Assert.AreEqual(100f, he.Brain.Drive("grn.cuticle.female.R1"));
            Assert.AreEqual(0f, he.Brain.Drive("grn.cuticle.female.L2"), "only the forelegs tap");
            Assert.AreEqual(0f, he.Brain.Drive("grn.cuticle.male.L1"));
            var aroused = he.Brain.Drive("court.P1.L");
            Assert.Greater(aroused, 10f);

            she.Mating.Leave();
            _ = new He(company, Vector3.zero, 0f);
            he.Run(1f);

            Assert.AreEqual(100f, he.Brain.Drive("grn.cuticle.male.L1"));
            Assert.AreEqual(0f, he.Brain.Drive("grn.cuticle.female.L1"));
            Assert.Less(he.Brain.Drive("court.P1.L"), aroused * 0.25f);
        }

        [Test]
        public void Aroused_he_goes_on_courting_a_fly_he_sees_and_falls_silent_when_she_is_gone()
        {
            var company = new FlyCompany();
            var he = new He(company, Behind, 0f);
            var she = new She(company, Vector3.zero, 0f);
            he.Run(6f);
            var tapping = he.Brain.Drive("court.P1.L");

            // She walks 15 mm ahead: out of reach of his forelegs, in his sight.
            she.Body.Position = Behind + new Vector3(0f, 0f, 15f);
            he.Run(15f);
            Assert.AreEqual(0f, he.Brain.Drive("grn.cuticle.female.L1"));
            Assert.Greater(he.Brain.Drive("court.P1.L"), 0.5f * tapping, "he sees her");

            // She is gone: his P1 falls silent within seconds.
            she.Body.Position = Behind + new Vector3(0f, 0f, 120f);
            he.Run(12f);
            Assert.Less(he.Brain.Drive("court.P1.L"), 0.1f * tapping);

            // Back within the minute, she arouses him by her sight alone.
            she.Body.Position = Behind + new Vector3(0f, 0f, 15f);
            he.Run(10f);
            Assert.Greater(he.Brain.Drive("court.P1.L"), 0.3f * tapping);

            // After five minutes without her, no more.
            she.Body.Position = Behind + new Vector3(0f, 0f, 120f);
            he.Run(300f, 0.5f);
            she.Body.Position = Behind + new Vector3(0f, 0f, 15f);
            he.Run(10f);
            Assert.Less(he.Brain.Drive("court.P1.L"), 0.1f * tapping);
        }

        [Test]
        public void He_sings_when_his_song_neurons_fire_with_the_wing_of_the_side_he_turns_to()
        {
            var he = new He(new FlyCompany(), Vector3.zero, 0f);
            he.Fire("dn.pIP10", 60f);
            he.Fire("dn.pMP2", 20f);
            he.Brain.Fire("dn.DNa02.R", 12f);

            he.Run(0.5f);

            Assert.AreEqual(220f, he.Court.Song);
            Assert.IsTrue(he.Court.SongPulsed);
            Assert.Greater(he.Bearing.RightWing, 0.5f);
            Assert.AreEqual(0f, he.Bearing.LeftWing);
            Assert.AreEqual("Courting, pulse song", he.Court.Behaviour);

            he.Fire("dn.pMP2", 0f);
            he.Run(Step);
            Assert.AreEqual(150f, he.Court.Song);
            Assert.IsFalse(he.Court.SongPulsed);

            he.Fire("dn.pIP10", 24f);
            he.Run(Step);
            Assert.AreEqual(150f, he.Court.Song, "he goes on down to the lower rate");

            he.Fire("dn.pIP10", 10f);
            he.Run(0.5f);
            Assert.AreEqual(0f, he.Court.Song);
            Assert.AreEqual(0f, he.Bearing.RightWing);

            he.Body.Grounded = false;
            he.Fire("dn.pIP10", 60f);
            he.Run(Step);
            Assert.AreEqual(0f, he.Court.Song, "not in the air");
        }

        [Test]
        public void He_mounts_only_a_female_that_opens_and_she_is_mated_only_after_seven_minutes()
        {
            var company = new FlyCompany();
            var he = new He(company, Behind, 0f);
            var she = new She(company, Vector3.zero, 0f);
            var feet = new Vector3[FlyAnatomy.Legs];
            he.Fire("dn.aSP22", 10f);

            for (var t = 0f; t < 4f; t += Step)
            {
                she.Run(Step);
                he.Run(Step);
            }

            Assert.IsNull(he.Court.Partner, "she is closed");
            Assert.AreEqual("Attempting copulation", he.Court.Behaviour);
            Assert.Greater(he.Bearing.Curl, 60f);
            Assert.AreEqual(40f, she.Brain.Drive("AN_SMP_2"), "a virgin");
            Assert.IsFalse(he.Court.TryHeld(out _, feet));

            // Her vpoDN has to fire for a while before she opens.
            she.Brain.Fire("DNp37", 30f);
            for (var t = 0f; t < 44f; t += Step)
            {
                she.Run(Step);
                he.Run(Step);
            }

            Assert.AreSame(she.Body, he.Court.Partner);
            Assert.AreSame(he.Body, she.Mating.Partner);
            Assert.IsTrue(he.Court.TryHeld(out _, feet));
            Assert.AreEqual("Copulating", he.Court.Behaviour);
            Assert.AreEqual("Copulating", she.Mating.Behaviour);
            Assert.Greater(she.Bearing.LeftWing, 0.3f, "her wings are held apart");
            Assert.AreEqual(0f, he.Court.Song);
            Assert.IsFalse(she.Mating.Take(new Body(FlySex.Male, Behind, 0f)), "another cannot mount her");

            // She loses her footing after five minutes: they part, and no sperm has gone over.
            he.Run(300f, 1f);
            she.Body.Grounded = false;
            he.Run(1f, 1f);
            she.Run(Step);
            Assert.IsNull(he.Court.Partner);
            Assert.IsNull(she.Mating.Partner);
            Assert.AreEqual("virgin", she.Mating.Condition);
            Assert.AreEqual(string.Empty, he.Court.Condition);

            she.Body.Grounded = true;
            for (var t = 0f; t < 4f; t += Step)
            {
                she.Run(Step);
                he.Run(Step);
            }

            Assert.AreSame(she.Body, he.Court.Partner, "he mounts again");
            var lasted = 0f;
            while (he.Court.Partner != null && lasted < 1600f)
            {
                he.Run(1f, 1f);
                lasted += 1f;
            }

            Assert.That(lasted, Is.InRange(1230f, 1520f), "a copulation ends by itself after about 23 minutes");
            she.Run(Step);
            Assert.AreEqual("mated", she.Mating.Condition);
            Assert.AreEqual("mated once", he.Court.Condition);
            Assert.AreEqual(0f, she.Brain.Drive("AN_SMP_2"), "her SAG neurons are silent");
            var readings = new SensorReading[2];
            he.Court.Report(readings, 0);
            Assert.AreEqual(60f, readings[1].Value, 0.5f, "what is left of his drive to mate");

            // With SAG silent her vpoDN stops firing in the brain; the board is told so.
            she.Brain.Fire("DNp37", 0f);
            she.Run(8f);
            for (var t = 0f; t < 4f; t += Step)
            {
                she.Run(Step);
                he.Run(Step);
            }

            Assert.IsNull(he.Court.Partner, "a mated female lets no male in");
        }

        [Test]
        public void She_lays_an_egg_only_on_soft_sweet_ground_and_stands_while_she_does()
        {
            var she = new She(new FlyCompany(), Vector3.zero, 0f);

            she.Run(1f);
            Assert.AreEqual(0f, she.Brain.Drive("SMP550"), "no egg is ready yet");

            she.Mating.Sense(30000f);
            Assert.AreEqual(60f, she.Brain.Drive("SMP550"));
            she.Run(8f);
            Assert.AreEqual(0, she.Ground.Count, "her egg-laying neurons are silent");

            she.Brain.Fire("oviDNa_a", 6f);
            she.Run(8f);
            Assert.AreEqual(0, she.Ground.Count, "bare hard ground");
            Assert.IsFalse(she.Mating.Still);

            she.Ground.Sugar = 20f;
            she.Ground.Hardness = 0.2f;
            she.Run(1f);
            Assert.IsTrue(she.Mating.Still);
            Assert.AreEqual("Laying an egg", she.Mating.Behaviour);
            Assert.Greater(she.Bearing.Curl, 0f);
            she.Run(6f);

            Assert.AreEqual(1, she.Ground.Count);
            Assert.IsFalse(she.Ground.Fertilised, "a virgin's egg");
            Assert.IsFalse(she.Mating.Still);
            Assert.AreEqual("virgin, 1 egg laid", she.Mating.Condition);
            Assert.AreEqual(0f, she.Brain.Drive("SMP550"));
        }
    }
}
