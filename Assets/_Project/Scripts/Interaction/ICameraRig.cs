using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    public interface ICameraRig
    {
        Camera Camera { get; }

        // How far away the thing the view is centred on is, millimetres.
        float Distance { get; }

        bool IsFollowing { get; }

        // The animal the view is pinned to, if any.
        IOrganism Followed { get; }

        // Flies to look at a point from the given distance.
        void Focus(Vector3 point, float distance);

        // Keeps an animal sharp wherever it goes, without moving the camera.
        void Attend(IOrganism organism);

        void Follow(IOrganism organism);

        void StopFollowing();

        void Overview();
    }
}
