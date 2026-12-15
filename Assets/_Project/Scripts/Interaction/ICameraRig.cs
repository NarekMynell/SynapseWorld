using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    public interface ICameraRig
    {
        Camera Camera { get; }

        float Distance { get; }

        bool IsFollowing { get; }

        void Focus(Vector3 point, float distance);

        void Follow(IOrganism organism);

        void StopFollowing();

        void Overview();
    }
}
