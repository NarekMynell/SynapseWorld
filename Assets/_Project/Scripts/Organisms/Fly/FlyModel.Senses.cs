using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // Sensory transduction. Each organ turns a physical quantity at its own position into firing of the receptor
    // neurons the connectome identifies. Rates are evoked rates: receptors are silent when nothing stimulates them.
    //
    // Vision is the exception to "write into the receptors". Photoreceptors and most of the optic lobe signal with
    // graded potentials, which a spiking model cannot carry (Shiu et al. 2024 exclude them for that reason). The
    // compound eyes are therefore sampled ommatidium by ommatidium, the one visual feature the body needs is computed
    // from them with the standard detector, and the result is written into the neurons that carry that feature out of
    // the optic lobe: looming into LPLC2 and LC4 (Klapoetke et al. 2017; von Reyn et al. 2017).
    internal sealed partial class FlyModel
    {
        private const int Columns = 12;
        private const int Rows = 8;
        private const float EyeRange = 120f;
        // Approach rates (speed over distance, 1/s) at which looming cells begin to respond and saturate.
        private const float LoomOnset = 12f;
        private const float LoomFull = 60f;
        private const float NeverSampled = -1f;

        private readonly List<(string Glomerulus, int[] Left, int[] Right)> _glomeruli = new List<(string, int[], int[])>();
        private readonly Vector3[] _eyeDirections = new Vector3[2 * Columns * Rows];
        private readonly float[] _eyeDistance = new float[2 * Columns * Rows];
        private readonly Collider[] _eyeObject = new Collider[2 * Columns * Rows];
        private readonly float[] _eyeApproach = new float[2 * Columns * Rows];
        private readonly float[] _eyeSampled = new float[2 * Columns * Rows];
        private int[] _loomLeft, _loomRight;
        private int[] _sugar, _bitter, _water, _salt, _lowSalt, _auditory, _windLeft, _windRight, _bristles, _tastePegs, _hot, _cold, _dry, _moist;
        private float[] _ornAdaptation;
        private int _visionCursor;
        private int _eyeMask;
        private float _bristleTouch;
        private float _contactSugar;
        private SurfaceMedium _underfoot;

        private void SetUpSenses(IConnectome c)
        {
            _eyeMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Organisms);
            for (var eye = 0; eye < 2; eye++)
            {
                var side = eye == 0 ? -1f : 1f;
                for (var r = 0; r < Rows; r++)
                {
                    for (var col = 0; col < Columns; col++)
                    {
                        var elevation = Mathf.Lerp(-55f, 70f, r / (Rows - 1f)) * Mathf.Deg2Rad;
                        var azimuth = Mathf.Lerp(-15f, 165f, col / (Columns - 1f)) * Mathf.Deg2Rad;
                        var index = (eye * Rows + r) * Columns + col;
                        _eyeDirections[index] = new Vector3(Mathf.Sin(azimuth) * side * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation));
                        _eyeDistance[index] = EyeRange;
                        _eyeSampled[index] = NeverSampled;
                    }
                }
            }

            _loomLeft = Concat(CellGroups.OrEmpty(c, "vpn.LPLC2.L"), CellGroups.OrEmpty(c, "vpn.LC4.L"));
            _loomRight = Concat(CellGroups.OrEmpty(c, "vpn.LPLC2.R"), CellGroups.OrEmpty(c, "vpn.LC4.R"));

            foreach (var group in c.Groups)
            {
                if (!group.Key.StartsWith("orn.", StringComparison.Ordinal)) continue;
                var left = new List<int>();
                var right = new List<int>();
                foreach (var cell in group.Value) (c.Cells.Sides[cell] == CellSide.Right ? right : left).Add(cell);
                _glomeruli.Add((group.Key.Substring(4), left.ToArray(), right.ToArray()));
            }

            _ornAdaptation = new float[_glomeruli.Count];
            _sugar = CellGroups.OrEmpty(c, "grn.sugar");
            _bitter = CellGroups.OrEmpty(c, "grn.bitter");
            _water = CellGroups.OrEmpty(c, "grn.water");
            _salt = CellGroups.OrEmpty(c, "grn.salt");
            _lowSalt = CellGroups.OrEmpty(c, "grn.lowsalt");
            _auditory = CellGroups.OrEmpty(c, "jo.auditory");
            _windLeft = CellGroups.OrEmpty(c, "jo.windgravity.L");
            _windRight = CellGroups.OrEmpty(c, "jo.windgravity.R");
            _bristles = CellGroups.OrEmpty(c, "mechano.bristle");
            _tastePegs = CellGroups.OrEmpty(c, "mechano.tastepeg");
            _hot = CellGroups.OrEmpty(c, "thermo.hot");
            _cold = CellGroups.OrEmpty(c, "thermo.cold");
            _dry = CellGroups.OrEmpty(c, "hygro.dry");
            _moist = CellGroups.OrEmpty(c, "hygro.moist");

            _channels.Add(new NeuralChannel("Looming detectors", "LPLC2 and LC4, both eyes", NeuralChannelKind.Sensory, Concat(_loomLeft, _loomRight)));
            _channels.Add(new NeuralChannel("Olfactory receptor neurons", "54 glomerular classes", NeuralChannelKind.Sensory, CellGroupsOfPrefix(c, "orn.")));
            _channels.Add(new NeuralChannel("Sugar GRNs", "sweet taste on contact", NeuralChannelKind.Sensory, _sugar));
            _channels.Add(new NeuralChannel("Bitter GRNs", "bitter and high salt", NeuralChannelKind.Sensory, _bitter));
            _channels.Add(new NeuralChannel("Johnston's organ", "sound and wind", NeuralChannelKind.Sensory, Concat(_auditory, _windLeft, _windRight)));
            _channels.Add(new NeuralChannel("Bristles", "touch", NeuralChannelKind.Sensory, _bristles));
        }

        private void SenseVision(float dt)
        {
            var eyePosition = _position + _rotation * FlyAnatomy.BrainOffset;
            var half = _eyeDirections.Length / 2;
            for (var k = 0; k < half; k++)
            {
                var i = _visionCursor;
                _visionCursor = (_visionCursor + 1) % _eyeDirections.Length;
                var direction = _rotation * _eyeDirections[i];
                var met = Physics.Raycast(eyePosition + direction * 0.5f, direction, out var hit, EyeRange, _eyeMask, QueryTriggerInteraction.Collide);
                var distance = met ? hit.distance + 0.5f : EyeRange;
                var seenObject = met ? hit.collider : null;
                var elapsed = Time - _eyeSampled[i];
                // The first look in a direction, or one after a jump in view, tells nothing about approach. Neither does
                // a facet whose line of sight has moved onto another object: that is an edge passing through the view, as
                // when the fly turns or walks past a stem, and looming cells answer expansion, not passing edges.
                var seen = ReferenceEquals(seenObject, _eyeObject[i]) && _eyeSampled[i] > NeverSampled && elapsed > 1e-4f && elapsed < 0.2f;
                _eyeObject[i] = seenObject;
                var closing = seen ? (_eyeDistance[i] - distance) / elapsed : 0f;
                _eyeApproach[i] = Mathf.Max(0f, closing) / Mathf.Max(distance, 0.5f);
                _eyeDistance[i] = distance;
                _eyeSampled[i] = Time;
            }

            float left = 0f, right = 0f;
            for (var i = 0; i < half; i++)
            {
                left += Mathf.InverseLerp(LoomOnset, LoomFull, _eyeApproach[i]);
                right += Mathf.InverseLerp(LoomOnset, LoomFull, _eyeApproach[half + i]);
            }

            // Looming cells sum expansion over a wide field: a quarter of the eye expanding fast drives them fully.
            left = Mathf.Clamp01(left / (half * 0.25f));
            right = Mathf.Clamp01(right / (half * 0.25f));
            CellGroups.Drive(_network, _loomLeft, 180f * left * _species.SensoryGain);
            CellGroups.Drive(_network, _loomRight, 180f * right * _species.SensoryGain);

            var light = _probe.Light(eyePosition);
            _readings[0] = new SensorReading("Light", light.Total, "W/m²", Mathf.Clamp01(light.Total / 200f));
            _readings[1] = new SensorReading("Looming", Mathf.Max(left, right) * 100f, "% of full", Mathf.Max(left, right));
        }

        // After the body is put somewhere else at once, the next look in each direction is a first look.
        private void ForgetView()
        {
            for (var i = 0; i < _eyeSampled.Length; i++) _eyeSampled[i] = NeverSampled;
        }

        private void SenseChemistry(float dt)
        {
            var left = _position + _rotation * FlyAnatomy.Antenna(-1f);
            var right = _position + _rotation * FlyAnatomy.Antenna(1f);
            var strongest = 0f;
            var strongestName = "none";
            for (var g = 0; g < _glomeruli.Count; g++)
            {
                var (name, leftCells, rightCells) = _glomeruli[g];
                var responseLeft = 0f;
                var responseRight = 0f;
                for (var o = 0; o < OdorantInfo.Count; o++)
                {
                    var odorant = (Odorant)o;
                    var w = FlyOlfaction.Tuning(name, odorant);
                    if (w <= 0f) continue;
                    var ambient = odorant == Odorant.CarbonDioxide ? 420f : 0f;
                    var k = FlyOlfaction.HalfResponse(odorant);
                    var cl = Mathf.Max(0f, _probe.Odor(odorant, left) - ambient);
                    var cr = Mathf.Max(0f, _probe.Odor(odorant, right) - ambient);
                    responseLeft += w * cl / (cl + k);
                    responseRight += w * cr / (cr + k);
                }

                // Receptor adaptation over a few seconds halves the response to a steady smell (Nagel & Wilson 2011).
                var mean = (responseLeft + responseRight) * 0.5f;
                _ornAdaptation[g] += (mean - _ornAdaptation[g]) * (1f - Mathf.Exp(-dt / 6f));
                var adapt = 1f - 0.55f * Mathf.Clamp01(_ornAdaptation[g]);
                CellGroups.Drive(_network, leftCells, 150f * Mathf.Clamp01(responseLeft) * adapt * _species.SensoryGain);
                CellGroups.Drive(_network, rightCells, 150f * Mathf.Clamp01(responseRight) * adapt * _species.SensoryGain);
                if (mean > strongest)
                {
                    strongest = mean;
                    strongestName = name;
                }
            }

            // Taste on contact: the tarsi of standing legs, and the labellum once the proboscis is down.
            var grounded = _state != FlyState.Flying;
            var extended = Proboscis > 0.6f;
            var contactPoint = extended ? _position + _rotation * FlyAnatomy.Labellum(Proboscis) : (_feet[0] + _feet[3]) * 0.5f;
            var taste = _probe.Taste(contactPoint + Vector3.down * 0.05f);
            var contact = !grounded ? 0f : extended ? 1f : 0.6f;
            var highSalt = Mathf.Max(0f, taste.Salt - 150f) / (taste.Salt + 300f);
            // Hunger sets the sensitivity of the sugar receptors themselves (Inagaki et al. 2012): a fed fly's sweet cells
            // answer the same sugar with a fraction of the firing, which is what ends a meal.
            var appetite = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(_hunger * 2.5f));
            CellGroups.Drive(_network, _sugar, contact * appetite * 160f * taste.Sugar / (taste.Sugar + 50f));
            // Bitter cells also report salt above ~150 mM (Zhang, Ni & Montell 2013), which is what makes brine aversive.
            CellGroups.Drive(_network, _bitter, contact * Mathf.Min(160f, 160f * taste.Bitter / (taste.Bitter + 1f) + 150f * highSalt));
            CellGroups.Drive(_network, _water, contact * 120f * Mathf.Clamp01(taste.Water - (taste.Sugar + taste.Salt) / 600f));
            CellGroups.Drive(_network, _salt, contact * 150f * highSalt);
            CellGroups.Drive(_network, _lowSalt, contact * 80f * Mathf.Min(taste.Salt, 150f) / (taste.Salt + 50f));
            // Taste pegs inside the labellum respond to soft, wet food being taken up, not to a bare surface.
            CellGroups.Drive(_network, _tastePegs, extended && taste.Hardness < 0.5f ? 60f * Mathf.Clamp01(Mathf.Max(taste.Water, taste.Sugar / 100f)) : 0f);
            _contactSugar = contact > 0f ? taste.Sugar : 0f;
            _readings[2] = new SensorReading("Odour", strongest, strongestName, Mathf.Clamp01(strongest));
            _readings[3] = new SensorReading("Sugar (contact)", contact > 0f ? taste.Sugar : 0f, "mM", Mathf.Clamp01(taste.Sugar / 300f) * Mathf.Sign(contact));
            _readings[4] = new SensorReading("Bitter, salt (contact)", contact > 0f ? taste.Bitter + taste.Salt * 0.01f : 0f, "mM", Mathf.Clamp01(taste.Bitter / 10f + highSalt) * Mathf.Sign(contact));
        }

        private void SenseMechanics(float dt)
        {
            var head = _position + _rotation * FlyAnatomy.BrainOffset;
            var env = _probe.Sample(head);

            // Johnston's organ: antennal sound receivers tuned near the 150-300 Hz courtship song band.
            var octaves = env.SoundFrequency > 0f ? Mathf.Log(env.SoundFrequency / 250f, 2f) : 10f;
            var band = Mathf.Exp(-octaves * octaves / (2f * 0.9f * 0.9f));
            var sound = Mathf.Clamp01(Mathf.Log10(Mathf.Max(env.SoundVelocity, 1e-4f) / 0.01f) / 2.5f) * band;
            CellGroups.Drive(_network, _auditory, 160f * sound + 40f * Mathf.Clamp01(env.Vibration / 20f));

            // Wind-sensitive JO neurons follow steady antennal deflection; each side reports air arriving from its own side.
            var flow = Quaternion.Inverse(_rotation) * env.Airflow;
            CellGroups.Drive(_network, _windLeft, 120f * Mathf.Clamp01(Mathf.Max(0f, flow.x) / 400f));
            CellGroups.Drive(_network, _windRight, 120f * Mathf.Clamp01(Mathf.Max(0f, -flow.x) / 400f));

            // Bristles: touch, substrate vibration felt through the legs, strong gusts.
            CellGroups.Drive(_network, _bristles, 150f * _bristleTouch + 25f * Mathf.Clamp01(env.Vibration / 10f) + 20f * Mathf.Clamp01((flow.magnitude - 150f) / 300f));
            _bristleTouch *= Mathf.Exp(-dt / 0.25f);

            // Arista thermoreceptors: hot cells above ~25 C, cold cells below ~20 C (Gallio et al. 2011).
            CellGroups.Drive(_network, _hot, 18f * Mathf.Max(0f, env.Temperature - 25f));
            CellGroups.Drive(_network, _cold, 15f * Mathf.Max(0f, 20f - env.Temperature));
            // Hygroreceptors of the sacculus: dry cells below ~55 % relative humidity, moist cells above ~85 %.
            CellGroups.Drive(_network, _dry, 70f * Mathf.Clamp01((0.55f - env.Humidity) / 0.4f));
            CellGroups.Drive(_network, _moist, 70f * Mathf.Clamp01((env.Humidity - 0.85f) / 0.15f));

            _readings[5] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(10f, 35f, env.Temperature));
            _readings[6] = new SensorReading("Humidity", env.Humidity * 100f, "% RH", env.Humidity);
            _readings[7] = new SensorReading("Sound (antennae)", env.SoundVelocity, "mm/s", sound);
            _readings[8] = new SensorReading("Air flow", env.Airflow.magnitude, "mm/s", Mathf.Clamp01(env.Airflow.magnitude / 300f));
        }

        private static int[] CellGroupsOfPrefix(IConnectome c, string prefix)
        {
            var list = new List<int>();
            foreach (var group in c.Groups) if (group.Key.StartsWith(prefix, StringComparison.Ordinal)) list.AddRange(group.Value);
            return list.ToArray();
        }

        private static int[] Concat(params int[][] groups)
        {
            var list = new List<int>();
            foreach (var g in groups) list.AddRange(g);
            return list.ToArray();
        }
    }
}
