namespace SynapseWorld.Habitat
{
    public static class HabitatLayers
    {
        public const string Habitat = "Habitat";
        public const string Water = "Water";
        public const string Organisms = "Organisms";

        // Solid for walking animals, transparent to light, vision and the pointer.
        public const string Glass = "Glass";

        // Living leaves and blades: an animal stands on them, but they give way to a falling stone, and the pointer
        // and the camera look past them.
        public const string Foliage = "Foliage";
    }
}
