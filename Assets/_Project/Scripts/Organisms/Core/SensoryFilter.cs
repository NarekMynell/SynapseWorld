using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Receptor adaptation: a slowly tracking reference level, so responses follow change more than absolute level.
    internal struct SensoryFilter
    {
        private float _adapted;
        private bool _primed;

        // Logarithmic contrast against the adapted level, clamped to +-4 natural log units.
        public float LogContrast(float value, float floor, float adaptSeconds, float dt)
        {
            var level = Mathf.Log(Mathf.Max(value, 0f) + floor);
            if (!_primed)
            {
                _adapted = level;
                _primed = true;
            }

            var contrast = level - _adapted;
            _adapted += (level - _adapted) * (1f - Mathf.Exp(-dt / Mathf.Max(adaptSeconds, 1e-3f)));
            return Mathf.Clamp(contrast, -4f, 4f);
        }

        // Linear change against the adapted level.
        public float Change(float value, float adaptSeconds, float dt)
        {
            if (!_primed)
            {
                _adapted = value;
                _primed = true;
            }

            var change = value - _adapted;
            _adapted += change * (1f - Mathf.Exp(-dt / Mathf.Max(adaptSeconds, 1e-3f)));
            return change;
        }
    }
}
