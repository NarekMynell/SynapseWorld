using UnityEngine;

namespace SynapseWorld.Interaction
{
    internal interface IScenePicker
    {
        ScenePick At(Vector2 screen);
    }
}
