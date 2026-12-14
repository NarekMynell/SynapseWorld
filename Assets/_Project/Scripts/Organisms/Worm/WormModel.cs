using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using UnityEngine;
using Random = System.Random;

namespace SynapseWorld.Organisms.Worm
{
    // Caenorhabditis elegans on a moist substrate.
    // Body: a 24-segment centreline driven by preferred curvature; its motion is the force-free solution of resistive
    // force theory (tangential and normal drag Ct, Cn), so undulation propels the worm only as far as the substrate's
    // drag anisotropy allows (Cn/Ct ~ 40 on wet agar or soil, ~1.5 in water).
    // Nervous system: the full graded connectome. Sensory transduction writes currents into the identified sensory
    // neurons; B-type motor neurons receive proprioceptive current from the bending of the body ahead of them (Wen et
    // al. 2012). Locomotor direction, speed and head steering are decoded from the command interneurons (AVA, AVD, AVE
    // vs AVB, PVC) and head motor neurons (SMD, RMD); the ventral-cord rhythm itself is a wave generator whose
    // wavelength and frequency adapt to drag (Fang-Yen et al. 2010), standing in for the cord's central pattern generator.
    internal sealed class WormModel : IOrganismModel, IWormPose
    {
        private const int Segments = 24;
        private const float BodyRadius = 0.04f;
        private const float CrawlFrequency = 0.45f;
        private const float SwimFrequency = 1.9f;
        private const float CrawlWavelength = 0.62f;
        private const float SwimWavelength = 1.5f;
        private const float CrawlCurvature = 7.5f;
        private const float SwimCurvature = 4.5f;
        private const float MuscleSeconds = 0.08f;
        private const float BodySubstep = 1f / 120f;
        private const float DecisionGain = 30f;
        private const float SteeringGain = 22f;
        private const float GroundRefreshSeconds = 0.1f;

        private readonly INeuralNetwork _network;
        private readonly IEnvironmentProbe _probe;
        private readonly IHabitatLayout _layout;
        private readonly IHabitatItems _items;
        private readonly SpeciesDefinition _species;
        private readonly Random _random;
        private readonly int _groundMask;
        private readonly float _length;
        private readonly float _segment;
        private readonly Vector3[] _nodes = new Vector3[Segments + 1];
        private readonly Vector2[] _shape = new Vector2[Segments + 1];
        private readonly Vector2[] _aligned = new Vector2[Segments + 1];
        private readonly float[] _curvature = new float[Segments + 1];
        private readonly float[] _radii = new float[Segments + 1];
        private readonly float[] _groundOffset = new float[Segments + 1];
        private readonly SensorReading[] _readings = new SensorReading[8];
        private readonly List<NeuralChannel> _channels = new List<NeuralChannel>();
        private readonly int[] _forward, _reverse, _steerDorsal, _steerVentral, _touchAnterior, _touchPosterior, _harsh, _nose;
        private readonly int[] _saltOn, _saltOff, _awa, _awb, _awc, _noci, _afd, _oxygen, _co2, _light, _foodMechano, _foodChemo, _pharynx;
        private readonly int[] _dorsalB, _ventralB;
        private SensoryFilter _saltFilter, _awcFilter, _awaFilter, _awbFilter, _thermoFilter, _co2Filter, _lightFilter;
        private float _phase;
        private float _direction = 1f;
        private float _reversalTime;
        private float _omega;
        private float _steer;
        private float _speed;
        private float _drive;
        private float _touchAnteriorLevel, _touchPosteriorLevel, _harshLevel, _noseLevel, _vibration;
        private float _bacteria;
        private float _groundTimer;
        private float _pendingBody;
        private float _wetness;
        private float _cultivation = 20f;

        public WormModel(INeuralNetwork network, IEnvironmentProbe probe, IHabitatLayout layout, IHabitatItems items, SpeciesDefinition species,
            Vector3 position, int seed)
        {
            _network = network;
            _probe = probe;
            _layout = layout;
            _items = items;
            _species = species;
            _random = new Random(seed);
            _groundMask = LayerMask.GetMask(HabitatLayers.Habitat);
            _length = species.BodyLength;
            _segment = _length / Segments;

            var c = network.Connectome;
            _forward = CellGroups.OrEmpty(c, "command.forward");
            _reverse = CellGroups.OrEmpty(c, "command.reverse");
            _steerDorsal = CellGroups.Named(c, "SMDDL", "SMDDR", "RMDDL", "RMDDR", "RMDL");
            _steerVentral = CellGroups.Named(c, "SMDVL", "SMDVR", "RMDVL", "RMDVR", "RMDR");
            _touchAnterior = CellGroups.OrEmpty(c, "touch.anterior");
            _touchPosterior = CellGroups.OrEmpty(c, "touch.posterior");
            _harsh = CellGroups.OrEmpty(c, "touch.harsh");
            _nose = CellGroups.OrEmpty(c, "touch.nose");
            _saltOn = CellGroups.OrEmpty(c, "salt.on");
            _saltOff = CellGroups.OrEmpty(c, "salt.off");
            _awa = CellGroups.OrEmpty(c, "odor.awa");
            _awb = CellGroups.OrEmpty(c, "odor.awb");
            _awc = CellGroups.OrEmpty(c, "odor.awc");
            _noci = CellGroups.OrEmpty(c, "nociception");
            _afd = CellGroups.OrEmpty(c, "thermo.afd");
            _oxygen = CellGroups.OrEmpty(c, "oxygen");
            _co2 = CellGroups.OrEmpty(c, "co2");
            _light = CellGroups.OrEmpty(c, "light");
            _foodMechano = CellGroups.OrEmpty(c, "food.mechano");
            _foodChemo = CellGroups.OrEmpty(c, "food.chemo");
            _pharynx = CellGroups.OrEmpty(c, "feeding.pharynx");
            _dorsalB = CellGroups.OrEmpty(c, "proprio.dorsal");
            _ventralB = CellGroups.OrEmpty(c, "proprio.ventral");

            _channels.Add(new NeuralChannel("Touch receptors", "ALM, AVM, PLM, PVM", NeuralChannelKind.Sensory, Concat(_touchAnterior, _touchPosterior)));
            _channels.Add(new NeuralChannel("Chemosensory", "ASE, AWA, AWC", NeuralChannelKind.Sensory, Concat(_saltOn, _saltOff, _awa, _awc)));
            _channels.Add(new NeuralChannel("Nociceptors", "ASH, ADL", NeuralChannelKind.Sensory, _noci));
            _channels.Add(new NeuralChannel("Thermosensory", "AFD", NeuralChannelKind.Sensory, _afd));
            _channels.Add(new NeuralChannel("Forward command", "AVB, PVC", NeuralChannelKind.Central, _forward));
            _channels.Add(new NeuralChannel("Reversal command", "AVA, AVD, AVE", NeuralChannelKind.Central, _reverse));
            _channels.Add(new NeuralChannel("Head motor", "SMD, RMD", NeuralChannelKind.Motor, Concat(_steerDorsal, _steerVentral)));
            _channels.Add(new NeuralChannel("B motor neurons", "DB, VB", NeuralChannelKind.Motor, Concat(_dorsalB, _ventralB)));

            var heading = (float)(_random.NextDouble() * Math.PI * 2.0);
            var forward = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading));
            for (var i = 0; i <= Segments; i++)
            {
                var s = (float)i / Segments;
                _radii[i] = BodyRadius * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.06f, 0.94f, s)), 0.55f) * (s > 0.8f ? Mathf.Lerp(1f, 0.35f, (s - 0.8f) / 0.2f) : 1f);
                _nodes[i] = position - forward * (s * _length);
                _groundOffset[i] = _layout.GroundHeight(_nodes[i].x, _nodes[i].z);
            }

            _phase = (float)_random.NextDouble() * Mathf.PI * 2f;
            SnapToGround();
        }

        public Vector3 Position => _nodes[Segments / 2];

        public Quaternion Rotation => Quaternion.LookRotation(Heading, Vector3.up);

        public Vector3 Heading => (_nodes[0] - _nodes[2]).sqrMagnitude > 1e-10f ? (_nodes[0] - _nodes[2]).normalized : Vector3.forward;

        public float Speed => _speed;

        public string Behaviour { get; private set; } = "Crawling forward";

        public Bounds Bounds
        {
            get
            {
                var b = new Bounds(_nodes[0], Vector3.one * 0.2f);
                for (var i = 1; i <= Segments; i++) b.Encapsulate(_nodes[i]);
                b.Expand(0.15f);
                return b;
            }
        }

        public float WingbeatFrequency => 0f;

        public float Footfall => Mathf.Clamp01(_speed / 0.4f) * 0.3f;

        public IReadOnlyList<SensorReading> Readings => _readings;

        public IReadOnlyList<NeuralChannel> Channels => _channels;

        public Matrix4x4 BodyToWorld => Matrix4x4.TRS(Position, Rotation, Vector3.one);

        public IReadOnlyList<Vector3> Nodes => _nodes;

        public IReadOnlyList<float> Radii => _radii;

        public float PharynxActivity { get; private set; }

        public void Sense(float dt)
        {
            if (dt <= 0f) return;
            var gain = _species.SensoryGain;
            var head = _nodes[0];
            var env = _probe.Sample(head);
            var taste = _probe.Taste(head);
            _wetness = env.Submerged ? 1f : taste.Moisture;
            _bacteria = taste.Bacteria;

            // ASE: ASEL depolarises to rising NaCl, ASER to falling (Suzuki et al. 2008).
            var salt = _saltFilter.LogContrast(taste.Salt, 1f, 4f, dt);
            CellGroups.Drive(_network, _saltOn, gain * 30f * Mathf.Max(0f, salt));
            CellGroups.Drive(_network, _saltOff, gain * 30f * Mathf.Max(0f, -salt));

            // AWA (diacetyl): ON; AWC (isoamyl alcohol, benzaldehyde): OFF cell, excited by odour removal (Chalasani 2007).
            var awa = _awaFilter.LogContrast(_probe.Odor(Odorant.Diacetyl, head), 0.001f, 6f, dt);
            CellGroups.Drive(_network, _awa, gain * 25f * Mathf.Max(0f, awa));
            var awcOdor = _probe.Odor(Odorant.IsoamylAlcohol, head) + _probe.Odor(Odorant.Benzaldehyde, head);
            var awc = _awcFilter.LogContrast(awcOdor, 0.001f, 4f, dt);
            CellGroups.Drive(_network, _awc, gain * 25f * Mathf.Max(0f, -awc));
            var awb = _awbFilter.LogContrast(_probe.Odor(Odorant.Nonanone, head), 0.001f, 4f, dt);
            CellGroups.Drive(_network, _awb, gain * 25f * Mathf.Max(0f, awb));

            // ASH/ADL nociception: hyperosmotic salt, quinine, acid, heavy nose touch; LITE-1 light avoidance.
            var noxious = Mathf.Clamp01(Mathf.Max(0f, taste.Salt - 400f) / 600f + taste.Bitter / 5f + taste.Acid / 50f);
            var lightLevel = env.Light.Weighted(1f, 0.3f, 0.02f, 0f);
            var light = Mathf.Max(0f, _lightFilter.LogContrast(lightLevel, 0.5f, 20f, dt)) + Mathf.Clamp01(lightLevel / 40f);
            CellGroups.Drive(_network, _noci, gain * (35f * noxious + 20f * _noseLevel));
            CellGroups.Drive(_network, _light, gain * 12f * light);

            // AFD: responds to warming above T* = cultivation temperature - 2 C (Clark et al. 2006).
            var warming = _thermoFilter.Change(env.Temperature, 10f, dt);
            var above = env.Temperature > _cultivation - 2f ? 1f : 0.2f;
            CellGroups.Drive(_network, _afd, gain * 25f * Mathf.Max(0f, warming) * above);

            // URX, AQR, PQR: tonic above ~15% O2; BAG: CO2 rise.
            CellGroups.Drive(_network, _oxygen, gain * 2f * Mathf.Max(0f, env.Oxygen - 15f));
            var co2 = _co2Filter.LogContrast(_probe.Odor(Odorant.CarbonDioxide, head), 50f, 5f, dt);
            CellGroups.Drive(_network, _co2, gain * 25f * Mathf.Max(0f, co2));

            // Food: dopaminergic mechanosensory neurons and ASI/ADF/ASG sense bacteria.
            CellGroups.Drive(_network, _foodMechano, gain * 15f * _bacteria);
            CellGroups.Drive(_network, _foodChemo, gain * 10f * _bacteria);

            // Mechanoreceptors: tool touches decay over ~0.4 s; plate taps reach every touch receptor.
            _vibration = env.Vibration;
            var tap = Mathf.Clamp01(_vibration / 5f);
            CellGroups.Drive(_network, _touchAnterior, gain * 30f * Mathf.Max(_touchAnteriorLevel, tap));
            CellGroups.Drive(_network, _touchPosterior, gain * 30f * Mathf.Max(_touchPosteriorLevel, tap));
            CellGroups.Drive(_network, _harsh, gain * 35f * _harshLevel);
            CellGroups.Drive(_network, _nose, gain * 20f * _noseLevel);
            var decay = Mathf.Exp(-dt / 0.4f);
            _touchAnteriorLevel *= decay;
            _touchPosteriorLevel *= decay;
            _harshLevel *= decay;
            _noseLevel *= decay;

            // Proprioception: B-type motor neurons sense the curvature of the body ahead (Wen et al. 2012).
            for (var i = 0; i < _dorsalB.Length; i++) _network.SetDrive(_dorsalB[i], 18f * Mathf.Max(0f, Curvature(0.2f + 0.65f * i / Mathf.Max(1, _dorsalB.Length - 1))));
            for (var i = 0; i < _ventralB.Length; i++) _network.SetDrive(_ventralB[i], 18f * Mathf.Max(0f, -Curvature(0.12f + 0.75f * i / Mathf.Max(1, _ventralB.Length - 1))));

            _readings[0] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(10f, 35f, env.Temperature));
            _readings[1] = new SensorReading("NaCl", taste.Salt, "mM", Mathf.Clamp01(taste.Salt / 200f));
            _readings[2] = new SensorReading("Diacetyl", _probe.Odor(Odorant.Diacetyl, head), "ppm", Mathf.Clamp01(_probe.Odor(Odorant.Diacetyl, head) * 4f));
            _readings[3] = new SensorReading("Bacteria", _bacteria, "", _bacteria);
            _readings[4] = new SensorReading("Oxygen", env.Oxygen, "%", env.Oxygen / 21f);
            _readings[5] = new SensorReading("CO2", _probe.Odor(Odorant.CarbonDioxide, head), "ppm", Mathf.Clamp01(_probe.Odor(Odorant.CarbonDioxide, head) / 3000f));
            _readings[6] = new SensorReading("UV + blue", lightLevel, "W/m²", Mathf.Clamp01(lightLevel / 60f));
            _readings[7] = new SensorReading("Vibration", _vibration, "mm/s", Mathf.Clamp01(_vibration / 10f));
        }

        public void Act(float dt)
        {
            if (dt <= 0f) return;
            Decide(dt);
            _pendingBody += dt;
            while (_pendingBody >= BodySubstep)
            {
                StepBody(BodySubstep);
                _pendingBody -= BodySubstep;
            }

            _groundTimer -= dt;
            if (_groundTimer <= 0f)
            {
                _groundTimer = GroundRefreshSeconds;
                RefreshGround();
            }

            SnapToGround();
            Feed(dt);
        }

        public void Touch(Vector3 point, float force)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i <= Segments; i++)
            {
                var d = (point - _nodes[i]).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            var s = (float)best / Segments;
            if (force > 0.55f) _harshLevel = Mathf.Max(_harshLevel, force);
            if (s < 0.08f) _noseLevel = Mathf.Max(_noseLevel, force);
            else if (s < 0.55f) _touchAnteriorLevel = Mathf.Max(_touchAnteriorLevel, force);
            else _touchPosteriorLevel = Mathf.Max(_touchPosteriorLevel, force);
        }

        public bool MapToWorld(Vector3[] bodyPoints, Vector3[] worldPoints, int count)
        {
            var frame = _network.Connectome.Metadata.Frame;
            if (frame == null) return false;
            var head = frame.HeadZ;
            var span = frame.TailZ - head;
            for (var p = 0; p < count; p++)
            {
                var b = bodyPoints[p];
                var s = Mathf.Clamp01((b.z - head) / span) * Segments;
                var i = Mathf.Min((int)s, Segments - 1);
                var f = s - i;
                var centre = Vector3.Lerp(_nodes[i], _nodes[i + 1], f);
                var tangent = (_nodes[i] - _nodes[i + 1]).normalized;
                var right = Vector3.Cross(Vector3.up, tangent).normalized;
                // Worms crawl on their side: the dorsoventral axis lies in the substrate plane.
                worldPoints[p] = centre + right * b.y + Vector3.up * (b.x + BodyRadius * 0.2f);
            }

            return true;
        }

        public void Dispose()
        {
        }

        private void Decide(float dt)
        {
            var forward = CellGroups.MeanActivity(_network, _forward);
            var reverse = CellGroups.MeanActivity(_network, _reverse);
            var decision = Mathf.Clamp((forward - reverse) * DecisionGain, -1f, 1f);
            _drive = Mathf.Lerp(_drive, decision, 1f - Mathf.Exp(-dt / 0.3f));
            var steer = (CellGroups.MeanActivity(_network, _steerDorsal) - CellGroups.MeanActivity(_network, _steerVentral)) * SteeringGain;
            _steer = Mathf.Lerp(_steer, Mathf.Clamp(steer, -1f, 1f), 1f - Mathf.Exp(-dt / 0.5f));
            PharynxActivity = Mathf.Clamp01(CellGroups.MeanActivity(_network, _pharynx) * 10f + _bacteria);

            if (_omega > 0f)
            {
                _omega -= dt;
                Behaviour = "Omega turn";
                return;
            }

            if (_direction > 0f && _drive < -0.25f)
            {
                _direction = -1f;
                _reversalTime = 0f;
            }
            else if (_direction < 0f)
            {
                _reversalTime += dt;
                if (_drive > 0.05f || _reversalTime > 6f)
                {
                    _direction = 1f;
                    // Long reversals usually end in a deep ventral omega bend (Gray et al. 2005).
                    if (_reversalTime > 1.2f && _random.NextDouble() < Mathf.Clamp01(_reversalTime / 4f)) _omega = 1.6f;
                }
            }

            Behaviour = _direction < 0f ? "Reversing" : _bacteria > 0.3f ? "Feeding on bacteria" : _drive > 0.3f ? "Crawling fast" : "Crawling forward";
            if (_wetness > 0.95f && _layout.IsSubmerged(_nodes[0])) Behaviour = "Swimming";
        }

        private float Curvature(float s)
        {
            var index = Mathf.Clamp(Mathf.RoundToInt(s * Segments), 1, Segments - 1);
            return _curvature[index] / CrawlCurvature;
        }

        private void StepBody(float dt)
        {
            var swim = _layout.IsSubmerged(_nodes[0]) ? 1f : Mathf.Clamp01((_wetness - 0.9f) * 10f);
            var dragRatio = Mathf.Lerp(40f, 1.5f, swim);
            var frequency = Mathf.Lerp(CrawlFrequency, SwimFrequency, swim);
            var wavelength = Mathf.Lerp(CrawlWavelength, SwimWavelength, swim);
            var amplitude = Mathf.Lerp(CrawlCurvature, SwimCurvature, swim) / _length;
            var vigour = _direction > 0f ? Mathf.Lerp(0.55f, 1.2f, (_drive + 1f) * 0.5f) : 1.1f;
            if (_bacteria > 0.3f && _direction > 0f) vigour *= 0.35f;

            _phase += 2f * Mathf.PI * frequency * vigour * dt;
            var k = 2f * Mathf.PI / wavelength;
            for (var i = 1; i < Segments; i++)
            {
                var s = (float)i / Segments;
                var target = amplitude * Mathf.Sin(_phase - _direction * k * s);
                if (s < 0.3f) target += _steer * amplitude * 0.8f * (1f - s / 0.3f);
                if (_omega > 0f) target = -amplitude * 1.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s * 1.1f));
                _curvature[i] += (target - _curvature[i]) * (1f - Mathf.Exp(-dt / MuscleSeconds));
            }

            BuildShape();
            AlignShape();
            var (velocity, spin, centre) = SolveRigidMotion(dragRatio, dt);
            var rotation = spin * dt;
            var cos = Mathf.Cos(rotation);
            var sin = Mathf.Sin(rotation);
            var before = _nodes[0];
            for (var i = 0; i <= Segments; i++)
            {
                var r = _aligned[i] - centre;
                var rotated = new Vector2(r.x * cos - r.y * sin, r.x * sin + r.y * cos);
                var p = centre + rotated + velocity * dt;
                _nodes[i] = new Vector3(p.x, _nodes[i].y, p.y);
            }

            KeepInside();
            _speed = Mathf.Lerp(_speed, Vector3.Distance(before, _nodes[0]) / dt, 0.05f);
        }

        // Centreline from curvature in the body frame, head at the origin pointing along +x.
        private void BuildShape()
        {
            var angle = 0f;
            _shape[0] = Vector2.zero;
            for (var i = 0; i < Segments; i++)
            {
                angle += _curvature[i] * _segment;
                _shape[i + 1] = _shape[i] + new Vector2(-Mathf.Cos(angle), -Mathf.Sin(angle)) * _segment;
            }
        }

        // Places the new shape where it best overlaps the current body (2-D Kabsch fit).
        private void AlignShape()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            for (var i = 0; i <= Segments; i++)
            {
                a += new Vector2(_nodes[i].x, _nodes[i].z);
                b += _shape[i];
            }

            a /= Segments + 1;
            b /= Segments + 1;
            float sxx = 0f, sxy = 0f;
            for (var i = 0; i <= Segments; i++)
            {
                var p = _shape[i] - b;
                var q = new Vector2(_nodes[i].x, _nodes[i].z) - a;
                sxx += p.x * q.x + p.y * q.y;
                sxy += p.x * q.y - p.y * q.x;
            }

            var theta = Mathf.Atan2(sxy, sxx);
            var cos = Mathf.Cos(theta);
            var sin = Mathf.Sin(theta);
            for (var i = 0; i <= Segments; i++)
            {
                var p = _shape[i] - b;
                _aligned[i] = a + new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
            }
        }

        // Rigid translation and rotation that make the total resistive force and torque on the body vanish.
        private (Vector2 Velocity, float Spin, Vector2 Centre) SolveRigidMotion(float dragRatio, float dt)
        {
            var centre = Vector2.zero;
            for (var i = 0; i <= Segments; i++) centre += _aligned[i];
            centre /= Segments + 1;

            double a11 = 0, a12 = 0, a13 = 0, a22 = 0, a23 = 0, a33 = 0, b1 = 0, b2 = 0, b3 = 0;
            for (var i = 0; i <= Segments; i++)
            {
                var previous = new Vector2(_nodes[i].x, _nodes[i].z);
                var u = (_aligned[i] - previous) / dt;
                var t = (_aligned[Mathf.Max(i - 1, 0)] - _aligned[Mathf.Min(i + 1, Segments)]).normalized;
                var n = new Vector2(-t.y, t.x);
                var r = _aligned[i] - centre;
                var w = new Vector2(-r.y, r.x);
                // M = t t^T + K n n^T (Ct = 1).
                double m11 = t.x * t.x + dragRatio * n.x * n.x;
                double m12 = t.x * t.y + dragRatio * n.x * n.y;
                double m22 = t.y * t.y + dragRatio * n.y * n.y;
                var mu = new Vector2((float)(m11 * u.x + m12 * u.y), (float)(m12 * u.x + m22 * u.y));
                var mw = new Vector2((float)(m11 * w.x + m12 * w.y), (float)(m12 * w.x + m22 * w.y));
                a11 += m11;
                a12 += m12;
                a22 += m22;
                a13 += mw.x;
                a23 += mw.y;
                a33 += r.x * mw.y - r.y * mw.x;
                b1 -= mu.x;
                b2 -= mu.y;
                b3 -= r.x * mu.y - r.y * mu.x;
            }

            // Symmetric 3x3 system [a11 a12 a13; a12 a22 a23; a13 a23 a33] x = b, solved by Cramer's rule.
            var det = a11 * (a22 * a33 - a23 * a23) - a12 * (a12 * a33 - a23 * a13) + a13 * (a12 * a23 - a22 * a13);
            if (Math.Abs(det) < 1e-12) return (Vector2.zero, 0f, centre);
            var vx = (b1 * (a22 * a33 - a23 * a23) - a12 * (b2 * a33 - a23 * b3) + a13 * (b2 * a23 - a22 * b3)) / det;
            var vy = (a11 * (b2 * a33 - a23 * b3) - b1 * (a12 * a33 - a23 * a13) + a13 * (a12 * b3 - b2 * a13)) / det;
            var om = (a11 * (a22 * b3 - b2 * a23) - a12 * (a12 * b3 - b2 * a13) + b1 * (a12 * a23 - a22 * a13)) / det;
            return (new Vector2((float)vx, (float)vy), (float)om, centre);
        }

        private void KeepInside()
        {
            var bounds = _layout.Interior;
            var margin = 0.5f;
            var push = Vector3.zero;
            if (_nodes[0].x < bounds.min.x + margin) push.x = bounds.min.x + margin - _nodes[0].x;
            if (_nodes[0].x > bounds.max.x - margin) push.x = bounds.max.x - margin - _nodes[0].x;
            if (_nodes[0].z < bounds.min.z + margin) push.z = bounds.min.z + margin - _nodes[0].z;
            if (_nodes[0].z > bounds.max.z - margin) push.z = bounds.max.z - margin - _nodes[0].z;
            if (push == Vector3.zero) return;
            for (var i = 0; i <= Segments; i++) _nodes[i] += push;
            _noseLevel = Mathf.Max(_noseLevel, 0.5f);
        }

        private void RefreshGround()
        {
            for (var i = 0; i <= Segments; i += 2)
            {
                var n = _nodes[i];
                var height = _layout.GroundHeight(n.x, n.z);
                if (Physics.Raycast(new Vector3(n.x, n.y + 6f, n.z), Vector3.down, out var hit, 12f, _groundMask, QueryTriggerInteraction.Ignore))
                {
                    height = hit.point.y;
                }

                _groundOffset[i] = height;
                if (i > 0) _groundOffset[i - 1] = (_groundOffset[i - 2] + height) * 0.5f;
            }
        }

        private void SnapToGround()
        {
            for (var i = 0; i <= Segments; i++)
            {
                var n = _nodes[i];
                var surface = Mathf.Max(_groundOffset[i], _layout.GroundHeight(n.x, n.z));
                if (_layout.IsInPool(n.x, n.z)) surface = Mathf.Max(surface, _layout.WaterLevel - 0.02f);
                _nodes[i] = new Vector3(n.x, surface + _radii[i], n.z);
            }
        }

        private void Feed(float dt)
        {
            if (_bacteria < 0.1f) return;
            if (_items.TryFind(_nodes[0], 0.5f, out var item) && item.Substance.Bacteria > 0f) item.Consume(dt * 0.00002f * PharynxActivity);
        }

        private static int[] Concat(params int[][] groups)
        {
            var list = new List<int>();
            foreach (var g in groups) list.AddRange(g);
            return list.ToArray();
        }
    }
}
