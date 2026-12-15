using UnityEngine;

namespace SynapseWorld.Habitat.Building
{
    // The instances of one scattered draw, for something that needs to move one of them.
    internal interface IScatterInstances
    {
        void SetMatrix(int index, Matrix4x4 matrix);
    }
}
