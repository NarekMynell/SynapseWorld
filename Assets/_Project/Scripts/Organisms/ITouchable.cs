using UnityEngine;

namespace SynapseWorld.Organisms
{
    public interface ITouchable
    {
        // Force 0..1: up to about 0.5 a gentle hair or eyelash touch, above that a harsh poke.
        void Touch(Vector3 point, float force);
    }
}
