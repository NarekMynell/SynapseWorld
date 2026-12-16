using SynapseWorld.Habitat;
using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    // Everything the pointer could mean at one place on screen.
    internal readonly struct ScenePick
    {
        public ScenePick(Ray ray, IOrganism animal, Vector3 onAnimal, IHabitatProp thing, bool hasSurface, Vector3 surface, Vector3 normal)
        {
            Ray = ray;
            Animal = animal;
            OnAnimal = onAnimal;
            Thing = thing;
            HasSurface = hasSurface;
            Surface = surface;
            Normal = normal;
        }

        public Ray Ray { get; }

        public IOrganism Animal { get; }

        public Vector3 OnAnimal { get; }

        public IHabitatProp Thing { get; }

        // The nearest solid or leafy surface, or the bottom of the pool seen through the water.
        public bool HasSurface { get; }

        public Vector3 Surface { get; }

        public Vector3 Normal { get; }
    }
}
