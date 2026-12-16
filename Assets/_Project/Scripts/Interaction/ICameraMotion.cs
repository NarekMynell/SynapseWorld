using UnityEngine;

namespace SynapseWorld.Interaction
{
    // The four movements a hand can ask of the view. Distances are in screen pixels, so the same movement of the hand
    // does the same on any display.
    internal interface ICameraMotion
    {
        // Turning starts about what is in the middle of the picture, or about the pinned animal.
        void BeginOrbit();

        void Orbit(Vector2 pixels);

        // Takes hold of what is under the pointer; it stays under the pointer while the view is dragged.
        void BeginPan(Vector2 screen);

        void Pan(Vector2 pixels);

        // Moves toward (positive) or away from what is under the pointer, which stays where it is on screen.
        void Zoom(float notches, Vector2 screen);

        // Glides along the view's own axes; the length of the vector is the speed, in view widths per second.
        void Glide(Vector3 direction, float seconds);
    }
}
