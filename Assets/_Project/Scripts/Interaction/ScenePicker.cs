using SynapseWorld.Habitat;
using SynapseWorld.Organisms;
using UnityEngine;

namespace SynapseWorld.Interaction
{
    // Finds what the pointer is on. Animals and pebbles are a few pixels across from the far side of the tank, so each
    // is also found a little beside itself; the nearest one is the one meant.
    internal sealed class ScenePicker : IScenePicker
    {
        private const float AnimalPixels = 16f;
        private const float ThingPixels = 7f;
        // Litter smaller than this on screen cannot be picked: from afar the ground is for turning the view.
        private const float SmallestThingPixels = 5f;

        private readonly ICameraRig _rig;
        private readonly IOrganismRegistry _registry;
        private readonly IHabitatProps _props;
        private readonly int _animals;
        private readonly int _solid;
        private readonly int _surfaces;

        public ScenePicker(ICameraRig rig, IOrganismRegistry registry, IHabitatProps props)
        {
            _rig = rig;
            _registry = registry;
            _props = props;
            _animals = LayerMask.GetMask(HabitatLayers.Organisms);
            _solid = LayerMask.GetMask(HabitatLayers.Habitat);
            _surfaces = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Foliage);
        }

        public ScenePick At(Vector2 screen)
        {
            var ray = _rig.Camera.ScreenPointToRay(screen);
            var onAnimal = Vector3.zero;
            IOrganism animal = null;
            if (Physics.Raycast(ray, out var body, 5000f, _animals, QueryTriggerInteraction.Collide) && _registry.TryFind(body.collider, out animal)) onAnimal = body.point;
            if (animal == null && (animal = NearestAnimal(screen)) != null) onAnimal = animal.Position;

            var hasSurface = Physics.Raycast(ray, out var surface, 5000f, _surfaces, QueryTriggerInteraction.Ignore);
            IHabitatProp thing = null;
            // While the view is pinned to an animal a drag always turns it, whatever lies in front.
            if (animal == null && !_rig.IsFollowing)
            {
                if (Physics.Raycast(ray, out var solid, 5000f, _solid, QueryTriggerInteraction.Ignore)) _props.TryFind(solid.collider, out thing);
                if (thing != null && PixelsAcross(thing) < SmallestThingPixels) thing = null;
                thing ??= NearestThing(ray);
            }

            return new ScenePick(ray, animal, onAnimal, thing, hasSurface, surface.point, surface.normal);
        }

        private IOrganism NearestAnimal(Vector2 screen)
        {
            IOrganism best = null;
            var bestDistance = AnimalPixels;
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                var point = _rig.Camera.WorldToScreenPoint(organisms[i].Position);
                if (point.z <= 0f) continue;
                var distance = Vector2.Distance(screen, point);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = organisms[i];
            }

            return best;
        }

        // The thing whose edge is nearest the pointer, within a few pixels, and in plain view.
        private IHabitatProp NearestThing(Ray ray)
        {
            IHabitatProp best = null;
            var bestScore = ThingPixels;
            var props = _props.All;
            for (var i = 0; i < props.Count; i++)
            {
                var toProp = props[i].Position - ray.origin;
                var depth = Vector3.Dot(toProp, ray.direction);
                if (depth <= 0f) continue;
                var pixel = PerPixel(depth);
                var radius = props[i].Radius * 0.8f / pixel;
                if (radius < SmallestThingPixels) continue;
                var score = Vector3.Cross(ray.direction, toProp).magnitude / pixel - radius;
                if (score >= bestScore) continue;
                bestScore = score;
                best = props[i];
            }

            if (best == null) return null;
            var target = best.Position;
            var hidden = Physics.Linecast(ray.origin, target, out var block, _solid, QueryTriggerInteraction.Ignore)
                         && Vector3.Distance(block.point, target) > best.Radius * 1.2f + 0.3f
                         && !(_props.TryFind(block.collider, out var front) && front == best);
            return hidden ? null : best;
        }

        private float PixelsAcross(IHabitatProp thing) => thing.Radius / PerPixel(Vector3.Distance(thing.Position, _rig.Camera.transform.position));

        private float PerPixel(float depth) => 2f * Mathf.Tan(_rig.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * depth / Mathf.Max(1, _rig.Camera.pixelHeight);
    }
}
