using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// Sounds computed as samples, made for a phone speaker: it plays almost nothing below about 400 Hz, so every sound
    /// carries its character above that and the low part is only for headphones.
    /// </summary>
    public static class DrillSounds
    {
        /// <summary>Fire: a wavering rush of air and random crackles. Four seconds, loops without a seam.</summary>
        public static float[] Fire(int rate)
        {
            var rng = new System.Random(7);
            int n = rate * 4, fade = rate / 4;
            var raw = new float[n + fade];
            float slow = 0f, fast = 0f, low = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = Noise(rng);
                // Band between the two low-passes (roughly 300 to 1800 Hz), plus a little rumble.
                fast += (white - fast) * 0.4f;
                slow += (white - slow) * 0.08f;
                low += (white - low) * 0.02f;
                float t = i / (float)rate;
                float waver = 0.7f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.75f * t) + 0.1f * Mathf.Sin(2f * Mathf.PI * 2.25f * t + 1f);
                raw[i] = ((fast - slow) * 1.1f + low * 0.5f) * waver;
            }
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                // The end runs into the beginning.
                float k = i < fade ? i / (float)fade : 1f;
                data[i] = raw[i] * Mathf.Sqrt(k) + (i < fade ? raw[n + i] * Mathf.Sqrt(1f - k) : 0f);
            }
            for (int c = 0; c < 56; c++)
            {
                int at = rng.Next(n);
                float loud = 0.15f + 0.65f * Mathf.Pow((float)rng.NextDouble(), 3f);
                float decay = 250f + 600f * (float)rng.NextDouble();
                float last = 0f;
                for (int i = 0; i < rate / 40; i++)
                {
                    float white = Noise(rng);
                    data[(at + i) % n] += (white - last * 0.6f) * loud * Mathf.Exp(-i / (float)rate * decay);
                    last = white;
                }
            }
            // Soft limit: the crackles do not force the rush of the fire down.
            for (int i = 0; i < n; i++) data[i] = data[i] / (1f + 1.2f * Mathf.Abs(data[i]));
            return Normalise(data, 0.85f);
        }

        /// <summary>A door falling shut: a wooden thud and the latch.</summary>
        public static float[] Door(int rate)
        {
            var rng = new System.Random(9);
            var data = new float[Mathf.RoundToInt(rate * 0.55f)];
            float body = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float white = Noise(rng);
                body += (white - body) * 0.3f;
                float thud = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 14f) * 0.4f
                    + Mathf.Sin(2f * Mathf.PI * 235f * t) * Mathf.Exp(-t * 18f) * 0.6f
                    + Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 22f) * 0.8f;
                float slap = body * Mathf.Exp(-t * 45f) * 1.2f;
                float u = t - 0.11f;
                float latch = u > 0f ? (white * 0.5f + Mathf.Sin(2f * Mathf.PI * 2100f * u) * 0.4f) * Mathf.Exp(-u * 70f) : 0f;
                data[i] = thud + slap + latch;
            }
            return Normalise(data, 0.95f);
        }

        /// <summary>A lever stopped by the pin: two dull metal knocks.</summary>
        public static float[] Locked(int rate)
        {
            var data = new float[Mathf.RoundToInt(rate * 0.22f)];
            for (int hit = 0; hit < 2; hit++)
            {
                int from = Mathf.RoundToInt(rate * 0.09f * hit);
                for (int i = from; i < data.Length; i++)
                {
                    float t = (i - from) / (float)rate;
                    data[i] += (Mathf.Sin(2f * Mathf.PI * 640f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1010f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 1730f * t))
                        * Mathf.Exp(-t * 55f) * Mathf.Clamp01(t * 2000f);
                }
            }
            return Normalise(data, 0.8f);
        }

        public static float[] Tick(int rate)
        {
            var data = new float[Mathf.RoundToInt(rate * 0.03f)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 220f) * Mathf.Clamp01(t * 3000f);
            }
            return Normalise(data, 0.7f);
        }

        /// <summary>Notes one after another, each ringing into the next.</summary>
        public static float[] Notes(int rate, float step, params float[] hertz)
        {
            const float ring = 0.45f;
            var data = new float[Mathf.RoundToInt(rate * (step * (hertz.Length - 1) + ring))];
            for (int k = 0; k < hertz.Length; k++)
            {
                int from = Mathf.RoundToInt(rate * step * k);
                int length = Mathf.Min(data.Length - from, Mathf.RoundToInt(rate * ring));
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Clamp01(t * 150f) * Mathf.Exp(-t * 7f) * Mathf.Clamp01((ring - t) * 30f);
                    data[from + i] += (Mathf.Sin(2f * Mathf.PI * hertz[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * hertz[k] * t)) * env;
                }
            }
            return Normalise(data, 0.75f);
        }

        static float Noise(System.Random rng)
        {
            return (float)(rng.NextDouble() * 2.0 - 1.0);
        }

        static float[] Normalise(float[] data, float to)
        {
            float peak = 0.001f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= to / peak;
            return data;
        }
    }
}
