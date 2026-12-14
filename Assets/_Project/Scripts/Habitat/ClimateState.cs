using System;

namespace SynapseWorld.Habitat
{
    public readonly struct ClimateState : IEquatable<ClimateState>
    {
        public ClimateState(float airTemperature, float humidity, float lightLevel, float ultraviolet, float blue, float green,
            float red, float timeOfDay, bool dayNightCycle, float windSpeed, float waterTemperature, float salinity, float soilMoisture)
        {
            AirTemperature = airTemperature;
            Humidity = humidity;
            LightLevel = lightLevel;
            Ultraviolet = ultraviolet;
            Blue = blue;
            Green = green;
            Red = red;
            TimeOfDay = timeOfDay;
            DayNightCycle = dayNightCycle;
            WindSpeed = windSpeed;
            WaterTemperature = waterTemperature;
            Salinity = salinity;
            SoilMoisture = soilMoisture;
        }

        public float AirTemperature { get; }

        public float Humidity { get; }

        // Lamp irradiance multiplier 0..1 (1 = about 200 W/m^2, bright daylight under glass).
        public float LightLevel { get; }

        public float Ultraviolet { get; }

        public float Blue { get; }

        public float Green { get; }

        public float Red { get; }

        // Hours, 0..24.
        public float TimeOfDay { get; }

        public bool DayNightCycle { get; }

        // mm/s across the tank.
        public float WindSpeed { get; }

        public float WaterTemperature { get; }

        public float Salinity { get; }

        public float SoilMoisture { get; }

        public bool Equals(ClimateState other) =>
            AirTemperature.Equals(other.AirTemperature) && Humidity.Equals(other.Humidity) && LightLevel.Equals(other.LightLevel) &&
            Ultraviolet.Equals(other.Ultraviolet) && Blue.Equals(other.Blue) && Green.Equals(other.Green) && Red.Equals(other.Red) &&
            TimeOfDay.Equals(other.TimeOfDay) && DayNightCycle == other.DayNightCycle && WindSpeed.Equals(other.WindSpeed) &&
            WaterTemperature.Equals(other.WaterTemperature) && Salinity.Equals(other.Salinity) && SoilMoisture.Equals(other.SoilMoisture);

        public override bool Equals(object obj) => obj is ClimateState other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(AirTemperature, Humidity, LightLevel, TimeOfDay, WindSpeed, WaterTemperature, Salinity);
    }
}
