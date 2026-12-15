using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal sealed partial class FlyModel
    {
        private const int Columns = 12;
        private const int Rows = 8;
        private const float EyeRange = 260f;

        private readonly List<(string Glomerulus, int[] Left, int[] Right)> _glomeruli = new List<(string, int[], int[])>();
        private readonly Vector3[] _eyeDirections = new Vector3[2 * Columns * Rows];
        private readonly float[] _luminance = new float[2 * Columns * Rows];
        private int[] _photoCells, _photoSample, _photoKind;
        private int[] _ocelli, _sugar, _bitter, _water, _salt, _lowSalt, _auditory, _windLeft, _windRight, _bristles, _tastePegs, _hot, _cold, _dry, _moist;
        private SensoryFilter _eyeAdaptLeft, _eyeAdaptRight, _ocellusFilter;
        private float[] _ornAdaptation;
        private int _visionCursor;
        private int _eyeMask;
        private float _eyeAdaptedLeft = 1f, _eyeAdaptedRight = 1f;

        private void SetUpSenses(IConnectome c)
        {
            _eyeMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Organisms, HabitatLayers.Water);
            for (var eye = 0; eye < 2; eye++)
            {
                var side = eye == 0 ? -1f : 1f;
                for (var r = 0; r < Rows; r++)
                {
                    for (var col = 0; col < Columns; col++)
                    {
                        var elevation = Mathf.Lerp(-55f, 70f, r / (Rows - 1f)) * Mathf.Deg2Rad;
                        var azimuth = Mathf.Lerp(-15f, 165f, col / (Columns - 1f)) * Mathf.Deg2Rad;
                        _eyeDirections[(eye * Rows + r) * Columns + col] = new Vector3(Mathf.Sin(azimuth) * side * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation));
                    }
                }
            }

            // Each photoreceptor terminal samples the ommatidial direction at its retinotopic position.
            var retina = c.Metadata.Retina;
            var cells = new List<int>();
            var samples = new List<int>();
            var kinds = new List<int>();
            if (retina != null)
            {
                for (var i = 0; i < retina.Index.Length; i++)
                {
                    var cell = retina.Index[i];
                    var eye = c.Cells.Sides[cell] == CellSide.Left ? 0 : 1;
                    var row = Mathf.Clamp(Mathf.RoundToInt((retina.Elevation[i] + 1f) * 0.5f * (Rows - 1)), 0, Rows - 1);
                    var column = Mathf.Clamp(Mathf.RoundToInt((1f - (retina.Azimuth[i] + 1f) * 0.5f) * (Columns - 1)), 0, Columns - 1);
                    var type = c.Cells.TypeOf(cell);
                    cells.Add(cell);
                    samples.Add((eye * Rows + row) * Columns + column);
                    kinds.Add(type == "R7" ? 1 : type == "R8" ? 2 : 0);
                }
            }

            _photoCells = cells.ToArray();
            _photoSample = samples.ToArray();
            _photoKind = kinds.ToArray();
            _ocelli = Concat(CellGroups.OrEmpty(c, "photo.ocellar.L"), CellGroups.OrEmpty(c, "photo.ocellar.R"));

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

            _channels.Add(new NeuralChannel("Photoreceptors", "R1-R8, retinotopic", NeuralChannelKind.Sensory, _photoCells));
            _channels.Add(new NeuralChannel("Olfactory receptor neurons", "54 glomerular classes", NeuralChannelKind.Sensory, CellGroupsOfPrefix(c, "orn.")));
            _channels.Add(new NeuralChannel("Sugar GRNs", "labellar sweet taste", NeuralChannelKind.Sensory, _sugar));
            _channels.Add(new NeuralChannel("Bitter GRNs", "labellar bitter taste", NeuralChannelKind.Sensory, _bitter));
            _channels.Add(new NeuralChannel("Johnston's organ", "sound, wind, gravity", NeuralChannelKind.Sensory, Concat(_auditory, _windLeft, _windRight)));
        }

        private void SenseVision(float dt)
        {
            var eyePosition = _position + _rotation * HeadOffset;
            var light = _probe.Light(eyePosition);
            var level = Mathf.Max(0.05f, light.Total);
            var toLamp = light.Direction;
            var batch = _eyeDirections.Length / 2;
            for (var k = 0; k < batch; k++)
            {
                var i = _visionCursor;
                _visionCursor = (_visionCursor + 1) % _eyeDirections.Length;
                var direction = _rotation * _eyeDirections[i];
                float factor;
                if (Physics.Raycast(eyePosition + direction * 0.45f, direction, out var hit, EyeRange, _eyeMask, QueryTriggerInteraction.Ignore))
                {
                    factor = 0.32f * Mathf.Max(0.15f, Vector3.Dot(hit.normal, toLamp));
                }
                else
                {
                    factor = 0.12f + 1.6f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(direction, toLamp)), 8f);
                }

                _luminance[i] = level * factor;
            }

            float meanLeft = 0f, meanRight = 0f;
            for (var i = 0; i < batch; i++)
            {
                meanLeft += _luminance[i];
                meanRight += _luminance[batch + i];
            }

            // Light adaptation: the reference luminance trails the eye's mean over about 1.5 s.
            meanLeft /= batch;
            meanRight /= batch;
            _eyeAdaptedLeft = meanLeft * Mathf.Exp(-_eyeAdaptLeft.LogContrast(meanLeft, 0.01f, 1.5f, dt));
            _eyeAdaptedRight = meanRight * Mathf.Exp(-_eyeAdaptRight.LogContrast(meanRight, 0.01f, 1.5f, dt));

            var total = Mathf.Max(1e-3f, light.Total);
            var uvShare = light.Ultraviolet / total;
            var blueShare = light.Blue / total;
            var greenShare = light.Green / total;
            for (var p = 0; p < _photoCells.Length; p++)
            {
                var sample = _photoSample[p];
                var adapted = sample < batch ? _eyeAdaptedLeft : _eyeAdaptedRight;
                var weight = _photoKind[p] == 1 ? 0.4f + 3f * uvShare : _photoKind[p] == 2 ? 0.4f + 1.5f * (blueShare + greenShare) : 1f;
                var contrast = Mathf.Log((_luminance[sample] * weight + 0.01f) / (adapted + 0.01f));
                _network.SetDrive(_photoCells[p], Mathf.Clamp(40f + 55f * contrast, 0f, 200f) * _species.SensoryGain);
            }

            var ocellar = _ocellusFilter.LogContrast(level * Mathf.Max(0.1f, Vector3.Dot(_rotation * Vector3.up, toLamp)), 0.1f, 1f, dt);
            CellGroups.Drive(_network, _ocelli, Mathf.Clamp(30f + 60f * ocellar, 0f, 200f));
            _readings[0] = new SensorReading("Light", level, "W/m²", Mathf.Clamp01(level / 200f));
        }

        private void SenseChemistry(float dt)
        {
            var head = _position + _rotation * HeadOffset;
            var left = head + _rotation * new Vector3(-0.15f, 0.1f, 0.15f);
            var right = head + _rotation * new Vector3(0.15f, 0.1f, 0.15f);
            var strongest = 0f;
            var strongestName = "None";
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

                var mean = (responseLeft + responseRight) * 0.5f;
                _ornAdaptation[g] += (mean - _ornAdaptation[g]) * (1f - Mathf.Exp(-dt / 6f));
                var adapt = 1f - 0.55f * _ornAdaptation[g];
                CellGroups.Drive(_network, leftCells, (8f + 140f * Mathf.Clamp01(responseLeft) * adapt) * _species.SensoryGain);
                CellGroups.Drive(_network, rightCells, (8f + 140f * Mathf.Clamp01(responseRight) * adapt) * _species.SensoryGain);
                if (mean > strongest)
                {
                    strongest = mean;
                    strongestName = name;
                }
            }

            // Labellum (proboscis tip when extended) and fore-tarsi touch the substrate.
            var labellum = _position + _rotation * new Vector3(0f, -0.45f - Proboscis * 0.35f, 1.25f);
            var taste = _probe.Taste(Proboscis > 0.3f ? labellum : (_feet[0] + _feet[3]) * 0.5f);
            var contact = _state == FlyState.Flying ? 0f : Proboscis > 0.3f ? 1f : 0.6f;
            CellGroups.Drive(_network, _sugar, contact * (2f + 160f * taste.Sugar / (taste.Sugar + 50f)));
            CellGroups.Drive(_network, _bitter, contact * (2f + 160f * taste.Bitter / (taste.Bitter + 1f)));
            CellGroups.Drive(_network, _water, contact * (2f + 120f * Mathf.Clamp01(taste.Water - (taste.Sugar + taste.Salt) / 600f)));
            CellGroups.Drive(_network, _salt, contact * (2f + 150f * Mathf.Max(0f, taste.Salt - 100f) / (taste.Salt + 200f)));
            CellGroups.Drive(_network, _lowSalt, contact * (2f + 80f * Mathf.Min(taste.Salt, 200f) / (taste.Salt + 50f)));
            CellGroups.Drive(_network, _tastePegs, Proboscis > 0.3f && taste.Hardness < 0.5f ? 60f : 0f);
            _groundTaste[0] = taste.Sugar;
            _groundTaste[1] = taste.Bitter;
            _readings[1] = new SensorReading("Odour", strongest, strongestName, Mathf.Clamp01(strongest));
            _readings[2] = new SensorReading("Sugar (contact)", taste.Sugar, "mM", Mathf.Clamp01(taste.Sugar / 300f));
            _readings[3] = new SensorReading("Bitter (contact)", taste.Bitter, "mM", Mathf.Clamp01(taste.Bitter / 10f));
        }

        private void SenseMechanics(float dt)
        {
            var head = _position + _rotation * HeadOffset;
            var env = _probe.Sample(head);

            // Johnston's organ: antennal sound receivers tuned near the 150-300 Hz courtship song band.
            var octaves = env.SoundFrequency > 0f ? Mathf.Log(env.SoundFrequency / 250f, 2f) : 10f;
            var band = Mathf.Exp(-octaves * octaves / (2f * 0.9f * 0.9f));
            var sound = Mathf.Clamp01(Mathf.Log10(Mathf.Max(env.SoundVelocity, 1e-4f) / 0.01f) / 2.5f) * band;
            CellGroups.Drive(_network, _auditory, 4f + 160f * sound + 40f * Mathf.Clamp01(env.Vibration / 20f));

            // JO-C/E neurons follow static antennal deflection: air flow and the pull of gravity on the arista.
            var flow = Quaternion.Inverse(_rotation) * env.Airflow;
            var gravity = Quaternion.Inverse(_rotation) * Vector3.down;
            CellGroups.Drive(_network, _windLeft, 15f + 2f * Mathf.Max(0f, flow.x) + 40f * Mathf.Max(0f, gravity.x) + 30f * Mathf.Max(0f, -gravity.y - 0.5f));
            CellGroups.Drive(_network, _windRight, 15f + 2f * Mathf.Max(0f, -flow.x) + 40f * Mathf.Max(0f, -gravity.x) + 30f * Mathf.Max(0f, -gravity.y - 0.5f));

            CellGroups.Drive(_network, _bristles, 150f * _bristleTouch + 25f * Mathf.Clamp01(env.Vibration / 10f) + 20f * Mathf.Clamp01(flow.magnitude / 300f));
            _bristleTouch *= Mathf.Exp(-dt / 0.25f);

            // Arista thermoreceptors: hot cells above ~25 C, cold cells below ~20 C; hygroreceptors for dry and moist air.
            CellGroups.Drive(_network, _hot, 3f + 18f * Mathf.Max(0f, env.Temperature - 25f));
            CellGroups.Drive(_network, _cold, 3f + 15f * Mathf.Max(0f, 20f - env.Temperature));
            CellGroups.Drive(_network, _dry, 5f + 70f * (1f - env.Humidity));
            CellGroups.Drive(_network, _moist, 5f + 70f * env.Humidity);

            _readings[4] = new SensorReading("Temperature", env.Temperature, "°C", Mathf.InverseLerp(10f, 35f, env.Temperature));
            _readings[5] = new SensorReading("Humidity", env.Humidity * 100f, "% RH", env.Humidity);
            _readings[6] = new SensorReading("Sound (JO)", env.SoundVelocity, "mm/s", sound);
            _readings[7] = new SensorReading("Air flow", env.Airflow.magnitude, "mm/s", Mathf.Clamp01(env.Airflow.magnitude / 300f));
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
