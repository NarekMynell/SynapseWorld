using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The antennae: what each glomerulus answers to, and what its receptor neurons are given. The air at each antenna is
    // read once for all the glomeruli, and a glomerulus whose answer has not changed is not written again.
    internal sealed class FlySmell
    {
        private readonly List<(string Glomerulus, int[] Left, int[] Right)> _glomeruli;
        // The odorants a glomerulus answers to, in order, each with its weight.
        private readonly int[][] _tunedTo;
        private readonly float[][] _tuning;
        private readonly float[] _adaptation;
        private readonly float[] _sentLeft, _sentRight;
        private readonly float[] _smellLeft = new float[OdorantInfo.Count];
        private readonly float[] _smellRight = new float[OdorantInfo.Count];
        private readonly float[] _halfResponse = new float[OdorantInfo.Count];

        // Each glomerulus by name, with the receptor neurons of the left and of the right antenna that end in it.
        public FlySmell(List<(string Glomerulus, int[] Left, int[] Right)> glomeruli)
        {
            _glomeruli = glomeruli;
            _adaptation = new float[_glomeruli.Count];
            _tunedTo = new int[_glomeruli.Count][];
            _tuning = new float[_glomeruli.Count][];
            _sentLeft = new float[_glomeruli.Count];
            _sentRight = new float[_glomeruli.Count];
            var odorants = new List<int>();
            var weights = new List<float>();
            for (var g = 0; g < _glomeruli.Count; g++)
            {
                odorants.Clear();
                weights.Clear();
                for (var o = 0; o < OdorantInfo.Count; o++)
                {
                    var w = FlyOlfaction.Tuning(_glomeruli[g].Glomerulus, (Odorant)o);
                    if (w <= 0f) continue;
                    odorants.Add(o);
                    weights.Add(w);
                }

                _tunedTo[g] = odorants.ToArray();
                _tuning[g] = weights.ToArray();
                _sentLeft[g] = _sentRight[g] = float.NaN;
            }

            for (var o = 0; o < OdorantInfo.Count; o++) _halfResponse[o] = FlyOlfaction.HalfResponse((Odorant)o);
        }

        public void Sense(IEnvironmentProbe probe, ISensoryInput network, Vector3 leftAntenna, Vector3 rightAntenna, float dt, float gain, out float strongest,
            out string strongestName)
        {
            strongest = 0f;
            strongestName = "none";
            for (var o = 0; o < OdorantInfo.Count; o++)
            {
                var odorant = (Odorant)o;
                var ambient = odorant == Odorant.CarbonDioxide ? 420f : 0f;
                _smellLeft[o] = Mathf.Max(0f, probe.Odor(odorant, leftAntenna) - ambient);
                _smellRight[o] = Mathf.Max(0f, probe.Odor(odorant, rightAntenna) - ambient);
            }

            var settle = 1f - Mathf.Exp(-dt / 6f);
            for (var g = 0; g < _glomeruli.Count; g++)
            {
                var tunedTo = _tunedTo[g];
                var tuning = _tuning[g];
                var responseLeft = 0f;
                var responseRight = 0f;
                for (var e = 0; e < tunedTo.Length; e++)
                {
                    var o = tunedTo[e];
                    var k = _halfResponse[o];
                    var cl = _smellLeft[o];
                    var cr = _smellRight[o];
                    responseLeft += tuning[e] * cl / (cl + k);
                    responseRight += tuning[e] * cr / (cr + k);
                }

                // Receptor adaptation over a few seconds halves the response to a steady smell (Nagel & Wilson 2011).
                var mean = (responseLeft + responseRight) * 0.5f;
                _adaptation[g] += (mean - _adaptation[g]) * settle;
                var adapt = 1f - 0.55f * Mathf.Clamp01(_adaptation[g]);
                var toLeft = 150f * Mathf.Clamp01(responseLeft) * adapt * gain;
                var toRight = 150f * Mathf.Clamp01(responseRight) * adapt * gain;
                if (toLeft != _sentLeft[g])
                {
                    _sentLeft[g] = toLeft;
                    CellGroups.Drive(network, _glomeruli[g].Left, toLeft);
                }

                if (toRight != _sentRight[g])
                {
                    _sentRight[g] = toRight;
                    CellGroups.Drive(network, _glomeruli[g].Right, toRight);
                }

                if (mean <= strongest) continue;
                strongest = mean;
                strongestName = _glomeruli[g].Glomerulus;
            }
        }
    }
}
