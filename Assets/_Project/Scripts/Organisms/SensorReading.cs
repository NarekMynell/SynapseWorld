namespace SynapseWorld.Organisms
{
    public readonly struct SensorReading
    {
        public SensorReading(string name, float value, string unit, float normalised)
        {
            Name = name;
            Value = value;
            Unit = unit;
            Normalised = normalised;
        }

        public string Name { get; }

        public float Value { get; }

        public string Unit { get; }

        // 0..1 for bar displays.
        public float Normalised { get; }
    }
}
