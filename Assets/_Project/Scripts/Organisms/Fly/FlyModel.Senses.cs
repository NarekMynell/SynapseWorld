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
        private readonly List<(string Glomerulus, int[] Left, int[] Right)> _glomeruli = new List<(string, int[], int[])>();
        // The few taste hairs of two feet count for this much of the many on the labellum.
        private const float TarsalShare = 0.6f;

        private readonly FlyEye _eye = new FlyEye();
        private int[] _loomLeft, _loomRight;
        private int[] _sugar, _bitter, _water, _salt, _lowSalt, _auditory, _windLeft, _windRight, _bristles, _tastePegs, _hot, _cold, _dry, _moist;
        private float[] _ornAdaptation;
        private float _bristleTouch;
        private float _mouthSugar;
        private SurfaceMedium _underfoot;

        private void SetUpSenses(IConnectome c)
        {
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
            _eye.Look(eyePosition, _rotation, Time, out var left, out var right);
            CellGroups.Drive(_network, _loomLeft, 180f * left * _species.SensoryGain);
            CellGroups.Drive(_network, _loomRight, 180f * right * _species.SensoryGain);

            var light = _probe.Light(eyePosition);
            _readings[0] = new SensorReading("Light", light.Total, "W/m²", Mathf.Clamp01(light.Total / 200f));
            _readings[1] = new SensorReading("Looming", Mathf.Max(left, right) * 100f, "% of full", Mathf.Max(left, right));
        }

        private void ForgetView() => _eye.Forget();

        private void SenseChemistry(float dt)
        {
            var leftAntenna = _position + _rotation * FlyAnatomy.Antenna(-1f);
            var rightAntenna = _position + _rotation * FlyAnatomy.Antenna(1f);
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
                    var cl = Mathf.Max(0f, _probe.Odor(odorant, leftAntenna) - ambient);
                    var cr = Mathf.Max(0f, _probe.Odor(odorant, rightAntenna) - ambient);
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

            // Taste on contact: the tarsi of the front legs as long as they stand, and the labellum once it is down too.
            var grounded = _state != FlyState.Flying;
            var extended = grounded && Proboscis > 0.5f;
            var sole = -(_rotation * Vector3.up) * 0.05f;
            var left = _probe.Taste(_feet[0] + sole);
            var right = _probe.Taste(_feet[3] + sole);
            var mouth = extended ? _probe.Taste(Mouth + sole) : default;
            // Hunger sets the sensitivity of the sugar receptors themselves (Inagaki et al. 2012): a fed fly's sweet cells
            // answer the same sugar with a fraction of the firing, which is what ends a meal.
            var appetite = Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(_hunger * 2.5f));
            var feet = grounded ? FlyTaste.Stronger(FlyTaste.Of(left, TarsalShare, appetite), FlyTaste.Of(right, TarsalShare, appetite)) : default;
            var taste = FlyTaste.Stronger(feet, extended ? FlyTaste.Of(mouth, 1f, appetite) : default);
            CellGroups.Drive(_network, _sugar, taste.Sugar);
            CellGroups.Drive(_network, _bitter, taste.Bitter);
            CellGroups.Drive(_network, _water, taste.Water);
            CellGroups.Drive(_network, _salt, taste.Salt);
            // Some of the sugar cells answer weak salt as well; they follow whichever is stronger.
            CellGroups.Drive(_network, _lowSalt, Mathf.Max(taste.Sugar, taste.LowSalt));
            // Taste pegs inside the labellum respond to soft, wet food being taken up, not to a bare surface.
            CellGroups.Drive(_network, _tastePegs, extended && mouth.Hardness < 0.5f ? 60f * Mathf.Clamp01(Mathf.Max(mouth.Water, mouth.Sugar / 100f)) : 0f);
            _mouthSugar = mouth.Sugar;
            var sugar = grounded ? Mathf.Max(mouth.Sugar, Mathf.Max(left.Sugar, right.Sugar)) : 0f;
            var bitter = grounded ? Mathf.Max(mouth.Bitter, Mathf.Max(left.Bitter, right.Bitter)) : 0f;
            var salt = grounded ? Mathf.Max(mouth.Salt, Mathf.Max(left.Salt, right.Salt)) : 0f;
            _readings[2] = new SensorReading("Odour", strongest, strongestName, Mathf.Clamp01(strongest));
            _readings[3] = new SensorReading("Sugar (contact)", sugar, "mM", Mathf.Clamp01(sugar / 300f));
            _readings[4] = new SensorReading("Bitter, salt (contact)", bitter + salt * 0.01f, "mM", Mathf.Clamp01(bitter / 10f + salt / 1000f));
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
            // The air the antennae feel is the air relative to the fly, so its own flight and its fall count too.
            var own = _state == FlyState.Flying ? _velocity : Vector3.zero;
            var flow = Quaternion.Inverse(_rotation) * (env.Airflow - own);
            // Air meeting the head from the front or from below deflects both antennae.
            var head_on = Mathf.Max(0f, -flow.z) + Mathf.Max(0f, flow.y);
            // The same neurons carry gravity: the antennae sag under their own weight, and the weight is what the neurons
            // read (Kamikouchi et al. 2009). It is gone in free fall, and grows as the body leans away from upright.
            var weight = _falling ? 0f : 1f - Vector3.Dot(_rotation * Vector3.up, Vector3.up);
            CellGroups.Drive(_network, _windLeft, 120f * Mathf.Clamp01((Mathf.Max(0f, flow.x) + head_on) / 400f) + 20f * weight * 0.5f);
            CellGroups.Drive(_network, _windRight, 120f * Mathf.Clamp01((Mathf.Max(0f, -flow.x) + head_on) / 400f) + 20f * weight * 0.5f);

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
            _readings[8] = new SensorReading("Air flow", flow.magnitude, "mm/s", Mathf.Clamp01(flow.magnitude / 300f));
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
