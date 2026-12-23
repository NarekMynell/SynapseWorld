using UnityEngine;

namespace SynapseWorld.Audio
{
    // Procedural recordings. Each returns a new clip owned by the caller.
    internal static class Synthesis
    {
        public static AudioClip RoomTone(int rate, float seconds, int seed)
        {
            var random = new System.Random(seed);
            var data = new float[(int)(rate * seconds)];
            float b0 = 0f, b1 = 0f, b2 = 0f, low = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var white = (float)(random.NextDouble() * 2.0 - 1.0);
                b0 = 0.99765f * b0 + white * 0.0990460f;
                b1 = 0.96300f * b1 + white * 0.2965164f;
                b2 = 0.57000f * b2 + white * 1.0526913f;
                var pink = (b0 + b1 + b2 + white * 0.1848f) * 0.11f;
                low += (pink - low) * 0.08f;
                var hum = Mathf.Sin(2f * Mathf.PI * 50f * i / rate) * 0.012f + Mathf.Sin(2f * Mathf.PI * 100f * i / rate) * 0.006f;
                data[i] = low * 0.6f + hum;
            }

            return Seamless("Room tone", data, rate);
        }

        public static AudioClip Water(int rate, float seconds, int seed)
        {
            var random = new System.Random(seed);
            var data = new float[(int)(rate * seconds)];
            float band = 0f, slow = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var white = (float)(random.NextDouble() * 2.0 - 1.0);
                slow += (white - slow) * 0.002f;
                band += (white - band) * 0.35f;
                data[i] = (band - slow) * 0.08f;
            }

            // Small bubbles: brief rising sinusoids (Minnaert resonance of millimetre bubbles, a few kHz).
            for (var b = 0; b < seconds * 6f; b++)
            {
                var start = random.Next(data.Length - rate / 10);
                var f0 = 900f + (float)random.NextDouble() * 2600f;
                var length = rate / 25;
                for (var k = 0; k < length; k++)
                {
                    var t = k / (float)rate;
                    data[start + k] += Mathf.Sin(2f * Mathf.PI * f0 * (1f + t * 8f) * t) * Mathf.Exp(-t * 90f) * 0.12f;
                }
            }

            return Seamless("Seawater", data, rate);
        }

        // One wing-beat cycle repeated: stroke reversals give a strong fundamental with odd and even harmonics.
        public static AudioClip Wingbeat(int rate, float fundamental)
        {
            var cycles = 40;
            var length = Mathf.RoundToInt(rate * cycles / fundamental);
            var data = new float[length];
            for (var i = 0; i < length; i++)
            {
                var phase = 2f * Mathf.PI * fundamental * i / rate;
                data[i] = 0.55f * Mathf.Sin(phase) + 0.28f * Mathf.Sin(2f * phase + 0.4f) + 0.16f * Mathf.Sin(3f * phase + 1.1f) + 0.08f * Mathf.Sin(4f * phase);
            }

            return Clip("Wing beat", data, rate);
        }

        // Pulse song of a courting fly: a cycle and a half of the carrier under a bell-shaped envelope, every 35 ms (Arthur et
        // al. 2013). Eight pulses, so that the clip closes on itself.
        public static AudioClip PulseSong(int rate, float carrier)
        {
            const float interval = 0.035f;
            const int pulses = 8;
            var length = Mathf.RoundToInt(rate * interval * pulses);
            var data = new float[length];
            var width = 0.75f / carrier;
            for (var i = 0; i < length; i++)
            {
                var t = i / (float)rate % interval - interval * 0.5f;
                data[i] = 0.6f * Mathf.Exp(-t * t / (2f * width * width)) * Mathf.Sin(2f * Mathf.PI * carrier * t);
            }

            return Clip("Pulse song", data, rate);
        }

        public static AudioClip Knock(int rate, bool glass)
        {
            var length = rate / 3;
            var data = new float[length];
            var random = new System.Random(glass ? 3 : 5);
            for (var i = 0; i < length; i++)
            {
                var t = i / (float)rate;
                var body = glass
                    ? Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-t * 28f) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2970f * t) * Mathf.Exp(-t * 45f) * 0.25f
                    : Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 22f) * 0.8f;
                var click = (float)(random.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 400f) * 0.5f;
                data[i] = body + click;
            }

            return Clip(glass ? "Glass knock" : "Substrate tap", data, rate);
        }

        public static AudioClip Sine(int rate, float frequency, string name)
        {
            var cycles = Mathf.Max(1, Mathf.RoundToInt(frequency * 0.5f));
            var length = Mathf.RoundToInt(rate * cycles / frequency);
            var data = new float[length];
            for (var i = 0; i < length; i++) data[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / rate) * 0.5f;
            return Clip(name, data, rate);
        }

        // Crackle of footsteps and crawling heard through a contact microphone.
        public static AudioClip Contact(int rate, float seconds, int seed)
        {
            var random = new System.Random(seed);
            var data = new float[(int)(rate * seconds)];
            for (var e = 0; e < seconds * 40f; e++)
            {
                var start = random.Next(data.Length - 400);
                var amplitude = 0.2f + (float)random.NextDouble() * 0.5f;
                for (var k = 0; k < 400; k++) data[start + k] += (float)(random.NextDouble() * 2.0 - 1.0) * amplitude * Mathf.Exp(-k / 40f);
            }

            return Seamless("Contact microphone", data, rate);
        }

        private static AudioClip Seamless(string name, float[] data, int rate)
        {
            var fade = Mathf.Min(rate / 5, data.Length / 4);
            for (var i = 0; i < fade; i++)
            {
                var w = i / (float)fade;
                data[i] = data[i] * w + data[data.Length - fade + i] * (1f - w);
            }

            System.Array.Resize(ref data, data.Length - fade);
            return Clip(name, data, rate);
        }

        private static AudioClip Clip(string name, float[] data, int rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
