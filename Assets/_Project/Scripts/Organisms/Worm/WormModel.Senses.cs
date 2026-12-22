using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What the worm's sense organs make of the world: receptor currents into identified sensory neurons.
    internal abstract partial class WormModel
    {
        // How strongly the end of the body that runs into something feels it, as a share of a saturating touch.
        private const float ObstacleTouch = 0.8f;
        // The answer to a touch dies away over so many seconds.
        private const float TouchSeconds = 1f;
        // Ascaroside levels, nM, below which changes are not felt: males answer ascr#3 from 1 pM (Srinivasan et al. 2008),
        // ASK is counted from 10 pM and ADL from 100 nM; receptor adaptation, s.
        private const float AskFloor = 0.01f;
        private const float AdlFloor = 100f;
        private const float PheromoneAdaptSeconds = 5f;
        // The olfactory neurons AWA and AWC stay answering a change of their odour for tens of seconds: turning is held
        // down for some 20 s after a rise of diacetyl (Larsch et al. 2015), and AWC stays active as long after an odour is
        // taken away (Chalasani et al. 2007).
        private const float OdourAdaptSeconds = 20f;
        // AWA with AIA answers a small rise in an odour nearly as much as a large one (Larsch et al. 2015). The cells of
        // this network do not amplify, so the receptor current itself saturates, at this contrast.
        private const float OdourFullContrast = 0.15f;
        // Worms climb a gradient of salt up to 200 mM and draw back from more (Hukema et al. 2006): from there ASH and ADL come
        // in, in full in the seawater of the pool, 600 mM.
        private const float SaltClimbed = 200f;
        private const float SaltFled = 600f;
        // ASH gets used to a repellent (Hilliard et al. 2005): its answer to one that lasts wears off in so many seconds,
        // set here so that a worm that stays in seawater comes to swim on.
        private const float RepellentAdaptSeconds = 40f;
        // Light through LITE-1, counted as ultraviolet, W/m²: blue light has a seventh of its power, and between a tenth and
        // the whole of the answer lie fifteen-fold in strength, so that daylight is hardly felt and a lamp held on the worm
        // is (Edwards et al. 2008). The answer does not fade while the light stays on. Current at the full answer, pA.
        private const float BlueAsUltraviolet = 1f / 7f;
        private const float HalfLight = 50f;
        private const float LightCurrent = 12f;
        // Ascarosides at the nose are read ten times a second, faster than any receptor of theirs answers.
        private const float ScentSampleSeconds = 0.1f;
        // The first and last stretch of the body that feel a touch as one at the nose or at the tail tip.
        private const float NoseShare = 0.08f;

        private SensoryFilter _saltFilter, _awcFilter, _awaFilter, _awbFilter, _thermoFilter, _co2Filter, _askFilter, _adlFilter;
        private float _touchAnteriorLevel, _touchPosteriorLevel, _harshLevel, _noseLevel, _vibration, _repellentKnown;
        private float _scentTimer;
        private float _cultivation = 20f;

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
            CellGroups.Drive(_network, _cells.SaltOn, gain * 30f * Mathf.Max(0f, salt));
            CellGroups.Drive(_network, _cells.SaltOff, gain * 30f * Mathf.Max(0f, -salt));

            // AWA (diacetyl): ON cell. AWC (isoamyl alcohol, benzaldehyde): OFF cell, excited when its odour falls
            // (Chalasani et al. 2007). What a mate gives off into the air reaches both.
            var diacetyl = _probe.Odor(Odorant.Diacetyl, head);
            var mate = MateScent(head);
            var awa = _awaFilter.LogContrast(diacetyl + mate, 0.001f, OdourAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Awa, gain * 25f * OdourAnswer(awa));
            var awcOdor = _probe.Odor(Odorant.IsoamylAlcohol, head) + _probe.Odor(Odorant.Benzaldehyde, head) + mate;
            var awc = _awcFilter.LogContrast(awcOdor, 0.001f, OdourAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Awc, gain * 25f * OdourAnswer(-awc));
            var awb = 25f * Mathf.Max(0f, _awbFilter.LogContrast(_probe.Odor(Odorant.Nonanone, head), 0.001f, 4f, dt));

            // ASH/ADL nociception: hyperosmotic salt, quinine, acid, heavy nose touch; LITE-1 light avoidance, by ASJ, ASH, AWB
            // and ASK. A cell that answers several of these is given them together.
            var repellent = Mathf.Clamp01(Mathf.Max(0f, taste.Salt - SaltClimbed) / (SaltFled - SaltClimbed) + taste.Bitter / 5f + taste.Acid / 50f);
            _repellentKnown = Mathf.Lerp(_repellentKnown, repellent, 1f - Mathf.Exp(-dt / RepellentAdaptSeconds));
            var noxious = Mathf.Max(0f, repellent - _repellentKnown);
            var lightLevel = env.Light.Weighted(1f, BlueAsUltraviolet, 0f, 0f);
            var light = LightCurrent * lightLevel * lightLevel / (lightLevel * lightLevel + HalfLight * HalfLight);
            CellGroups.Drive(_network, _cells.Ash, gain * (ReceptorCurrent * Mathf.Max(noxious, _noseLevel) + light));
            CellGroups.Drive(_network, _cells.Awb, gain * (awb + light));
            CellGroups.Drive(_network, _cells.Asj, gain * light);

            // Ascarosides in the water of the ground. ASK is an OFF cell: its calcium falls when they come and rises when
            // they go (Macosko et al. 2009), and with CEM it draws males to hermaphrodites (Srinivasan et al. 2008). ADL
            // drives the hermaphrodite away from them (Jang et al. 2012), but only at the levels of a crowd, a hundred times
            // those that draw males; ASK and ADL are driven once, each by what reaches it.
            _scentTimer -= dt;
            if (_scentTimer <= 0f)
            {
                _scentTimer = ScentSampleSeconds;
                Ascaroside = _probe.Ascaroside(head);
            }

            var ask = _askFilter.LogContrast(Ascaroside, AskFloor, PheromoneAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Ask, gain * (light + AskShare * 25f * Mathf.Max(0f, -ask)));
            var adl = _adlFilter.LogContrast(Ascaroside, AdlFloor, PheromoneAdaptSeconds, dt);
            CellGroups.Drive(_network, _cells.Adl, gain * (ReceptorCurrent * noxious + AdlShare * 25f * Mathf.Max(0f, adl)));

            // AFD: responds to warming above T* = cultivation temperature - 2 C (Clark et al. 2006).
            var warming = _thermoFilter.Change(env.Temperature, 10f, dt);
            var above = env.Temperature > _cultivation - 2f ? 1f : 0.2f;
            CellGroups.Drive(_network, _cells.Afd, gain * 25f * Mathf.Max(0f, warming) * above);

            // URX, AQR, PQR: tonic above ~15% O2; BAG: CO2 rise.
            CellGroups.Drive(_network, _cells.Oxygen, gain * 2f * Mathf.Max(0f, env.Oxygen - 15f));
            var carbonDioxide = _probe.Odor(Odorant.CarbonDioxide, head);
            var co2 = _co2Filter.LogContrast(carbonDioxide, 50f, 5f, dt);
            CellGroups.Drive(_network, _cells.Co2, gain * 25f * Mathf.Max(0f, co2));

            // Food: dopaminergic mechanosensory neurons and ASI/ADF/ASG sense bacteria.
            CellGroups.Drive(_network, _cells.FoodMechano, gain * LawnTextureCurrent * _bacteria);
            CellGroups.Drive(_network, _cells.FoodChemo, gain * 10f * _bacteria);

            // Mechanoreceptors: a tap on the plate reaches every touch receptor.
            _vibration = env.Vibration;
            var tap = Mathf.Clamp01(_vibration / 5f);
            CellGroups.Drive(_network, _cells.TouchAnterior, gain * ReceptorCurrent * Mathf.Max(_touchAnteriorLevel, tap));
            CellGroups.Drive(_network, _cells.TouchPosterior, gain * ReceptorCurrent * Mathf.Max(_touchPosteriorLevel, tap));
            CellGroups.Drive(_network, _cells.Flp, gain * ReceptorCurrent * Mathf.Max(_noseLevel, _harshLevel));
            CellGroups.Drive(_network, _cells.Pvd, gain * ReceptorCurrent * _harshLevel);
            CellGroups.Drive(_network, _cells.NoseTip, gain * ReceptorCurrent * _noseLevel);
            var decay = Mathf.Exp(-dt / TouchSeconds);
            _touchAnteriorLevel *= decay;
            _touchPosteriorLevel *= decay;
            _harshLevel *= decay;
            _noseLevel *= decay;

            // Metabolic rate, and with it the tempo of muscle, roughly doubles for every 10 C (Q10 about 2).
            _tempo = Mathf.Pow(2f, (Mathf.Clamp(env.Temperature, 8f, 32f) - 20f) / 10f);
            _motor.Stretch(dt, Order);

            _readings[0] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(10f, 35f, env.Temperature));
            _readings[1] = new SensorReading("NaCl", taste.Salt, "mM", Mathf.Clamp01(taste.Salt / 200f));
            _readings[2] = new SensorReading("Diacetyl", diacetyl, "ppm", Mathf.Clamp01(diacetyl * 4f));
            _readings[3] = new SensorReading("Bacteria", _bacteria, "", _bacteria);
            _readings[4] = new SensorReading("Oxygen", env.Oxygen, "%", env.Oxygen / 21f);
            _readings[5] = new SensorReading("CO2", carbonDioxide, "ppm", Mathf.Clamp01(carbonDioxide / 3000f));
            _readings[6] = new SensorReading("UV + blue", lightLevel, "W/m²", Mathf.Clamp01(lightLevel / 60f));
            _readings[7] = new SensorReading("Vibration", _vibration, "mm/s", Mathf.Clamp01(_vibration / 10f));
            _readings[8] = new SensorReading("Ascarosides", Ascaroside * 1000f, "pM", Mathf.Clamp01(Mathf.Log10(1f + Ascaroside * 1000f) / 3f));
            _readings.RemoveRange(SharedReadings, _readings.Count - SharedReadings);
            SenseMore(dt);
        }

        // What this sex smells of a mate in the air, in the units of the other odours.
        protected virtual float MateScent(Vector3 head) => 0f;

        private static float OdourAnswer(float contrast) => 1f - Mathf.Exp(-Mathf.Max(0f, contrast) / OdourFullContrast);

        public void Touch(Vector3 point, float force)
        {
            _frame.Nearest(point, out var segment, out var along, out _, out _);
            var s = (segment + along) / Last;
            var gentle = force / (force + GentleHalfForce);
            _harshLevel = Mathf.Max(_harshLevel, Mathf.InverseLerp(0.4f, 0.7f, force));
            if (s < NoseShare) _noseLevel = Mathf.Max(_noseLevel, gentle);
            else if (s < 0.55f) _touchAnteriorLevel = Mathf.Max(_touchAnteriorLevel, gentle);
            else _touchPosteriorLevel = Mathf.Max(_touchPosteriorLevel, gentle);
        }

        // Another body in the way. Running an end of the body into it is felt as running into anything else is; flanks
        // that glide past each other hardly notice it.
        public void Feel(int node, float nx, float nz, float share)
        {
            if (node > 1 && node < Last - 1) return;
            var end = node <= 1 ? 0 : Last;
            var outward = end == 0 ? _posture.AxisAt(0) : -_posture.AxisAt(Last);
            var press = Mathf.Max(0f, -(outward.x * nx + outward.z * nz));
            Bump(end, ObstacleTouch * press * press * Mathf.Clamp01(share));
        }

        private void Bump(int end, float level)
        {
            if (end == 0) _noseLevel = Mathf.Max(_noseLevel, level);
            else _touchPosteriorLevel = Mathf.Max(_touchPosteriorLevel, level);
        }
    }
}
