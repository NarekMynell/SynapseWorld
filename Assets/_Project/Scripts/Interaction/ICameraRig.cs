using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    public interface ICameraRig
    {
        Camera Camera { get; }

        float Distance { get; }

        bool IsFollowing { get; }

        // The animal the view is pinned to, if any.
        IOrganism Followed { get; }

        // Moves the view to look at a point from the given distance.
        void Focus(Vector3 point, float distance);

        // Keeps a point sharp without moving the camera: what the user last pointed at.
        void Attend(Vector3 point);

        // Keeps an animal sharp wherever it goes, without moving the camera.
        void Attend(IOrganism organism);

        void Follow(IOrganism organism);

        void StopFollowing();

        void Overview();
    }
}
