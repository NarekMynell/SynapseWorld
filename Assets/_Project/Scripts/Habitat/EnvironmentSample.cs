using UnityEngine;

namespace SynapseWorld.Habitat
{
    public readonly struct EnvironmentSample
    {
        public EnvironmentSample(float temperature, float humidity, bool submerged, float salinity, float oxygen,
            LightSample light, float vibration, float vibrationFrequency, float soundVelocity, float soundFrequency, Vector3 airflow)
        {
            Temperature = temperature;
            Humidity = humidity;
            Submerged = submerged;
            Salinity = salinity;
            Oxygen = oxygen;
            Light = light;
            Vibration = vibration;
            VibrationFrequency = vibrationFrequency;
            SoundVelocity = soundVelocity;
            SoundFrequency = soundFrequency;
            Airflow = airflow;
        }

        // Air or water temperature, degrees C.
        public float Temperature { get; }

        // Relative humidity 0..1 (1 under water).
        public float Humidity { get; }

        public bool Submerged { get; }

        // Practical salinity units (about g/kg); 0 in air.
        public float Salinity { get; }

        // Oxygen, percent of atmosphere (or air-equivalent in water).
        public float Oxygen { get; }

        public LightSample Light { get; }

        // Substrate or water-borne vibration velocity amplitude, mm/s.
        public float Vibration { get; }

        public float VibrationFrequency { get; }

        // Acoustic particle velocity amplitude, mm/s: what antennae and hairs detect in the near field.
        public float SoundVelocity { get; }

        public float SoundFrequency { get; }

        // Air movement, mm/s.
        public Vector3 Airflow { get; }
    }
}
