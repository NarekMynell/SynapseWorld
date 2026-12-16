using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal interface ICameraLens
    {
        // Sharpens the picture at a distance, and clears what stands between the lens and its subject. A subject with
        // no radius is a place, not an animal: only what touches the lens is cleared.
        void Look(Vector3 subject, float subjectRadius, float distance, float seconds);
    }
}
