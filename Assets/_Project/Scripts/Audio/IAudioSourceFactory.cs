using UnityEngine;

namespace SynapseWorld.Audio
{
    internal interface IAudioSourceFactory
    {
        AudioSource Create(string name, bool spatial, float near, float far);
    }
}
