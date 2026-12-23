using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The skeleton of a fly, posed.
    internal interface IFlyPosture
    {
        // The three rows of the matrix that moves every part of the skin, as the shader wants them.
        Vector4[] Rows { get; }

        void Take(IFlyPose pose);
    }
}
