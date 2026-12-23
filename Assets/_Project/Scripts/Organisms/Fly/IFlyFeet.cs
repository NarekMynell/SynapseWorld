using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The six feet of a fly: where they stand, how they step and what they hold on to. The body is given as the place of
    // the thorax and its rotation; what comes back is the body as its legs draw it.
    internal interface IFlyFeet
    {
        // Left front to hind, then right.
        IReadOnlyList<Vector3> Places { get; }

        // Tripod gait at a speed in mm/s and a turn in degrees per second. A foot on the ground stays where it was put;
        // the body travels over it.
        Pose Walk(Pose body, float speed, float turn, float dt);

        // A foot that the walk left in the air comes down, and one that the body has moved off makes a step.
        Pose Stand(Pose body, float dt);

        // All feet down at once, under a body that has just been set down or has landed.
        void SetDown(Pose body);

        // The legs of a body in the air.
        void Hang(Pose body);

        // The feet where something else holds them: on another fly.
        void Grip(Vector3[] holds);

        // The way a body turns its back on this footing.
        Vector3 Facing(Vector3 footing, Vector3 up);
    }
}
