using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Anything in the habitat that can be picked up and put down somewhere else: a stone, a twig, a leaf, food.
    public interface IHabitatProp
    {
        string Label { get; }

        Vector3 Position { get; }

        // Rough size, millimetres.
        float Radius { get; }

        // A carried prop is out of the world: nothing stands on it or bumps into it until it is put down.
        void SetCarried(bool carried);

        // Rests the prop on a surface point with the given normal.
        void MoveTo(Vector3 point, Vector3 normal);
    }
}
