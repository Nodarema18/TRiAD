using UnityEngine;

namespace Triad.Game
{
    /// <summary>Placeholder sounds, synthesised at start-up so no audio files are needed.</summary>
    public sealed class SoundBank
    {
        private const int Rate = 22050;
        private readonly System.Random random = new System.Random(13);

        public SoundBank()
        {
            Footstep = Noise("Footstep", 0.12f, 0.12f, 30f);
            Swing = Noise("Swing", 0.25f, 0.35f, 12f);
            Hit = Tone("Hit", 0.3f, 85f, 45f, 12f, 0.5f);
            Door = Tone("Door", 0.5f, 60f, 95f, 4f, 0.35f);
            Pulse = Tone("Pulse", 0.7f, 420f, 180f, 5f, 0f);
            Heartbeat = MakeHeartbeat();
            Murmur = MakeMurmur();
            Ambience = MakeAmbience();
        }

        public AudioClip Footstep { get; }
        public AudioClip Swing { get; }
        public AudioClip Hit { get; }
        public AudioClip Door { get; }
        public AudioClip Pulse { get; }
        public AudioClip Heartbeat { get; }
        public AudioClip Murmur { get; }
        public AudioClip Ambience { get; }

        /// <summary>Filtered noise burst. A lower smoothing value gives a duller sound.</summary>
        private AudioClip Noise(string name, float seconds, float smoothing, float decay)
        {
            float[] data = new float[(int)(seconds * Rate)];
            float value = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float time = i / (float)Rate;
                value += (White() - value) * smoothing;
                data[i] = value * Mathf.Exp(-decay * time) * 2f;
            }

            return Finish(name, data);
        }

        private AudioClip Tone(string name, float seconds, float fromHertz, float toHertz, float decay, float grit)
        {
            float[] data = new float[(int)(seconds * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float time = i / (float)Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(fromHertz, toHertz, time / seconds) / Rate;
                data[i] = (Mathf.Sin(phase) + White() * grit) * Mathf.Exp(-decay * time) * 0.7f;
            }

            return Finish(name, data);
        }

        private AudioClip MakeHeartbeat()
        {
            float[] data = new float[(int)(0.5f * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float time = i / (float)Rate;
                float second = Mathf.Max(0f, time - 0.2f);
                float first = Mathf.Sin(2f * Mathf.PI * 52f * time) * Mathf.Exp(-22f * time);
                float echo = time > 0.2f ? Mathf.Sin(2f * Mathf.PI * 46f * second) * Mathf.Exp(-22f * second) * 0.7f : 0f;
                data[i] = first + echo;
            }

            return Finish("Heartbeat", data);
        }

        /// <summary>Speech-like mumble; each character plays it at their own pitch.</summary>
        private AudioClip MakeMurmur()
        {
            float[] data = new float[(int)(1.1f * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float time = i / (float)Rate;
                float hertz = 125f + 22f * Mathf.Sin(time * 9f) - 20f * time;
                phase += 2f * Mathf.PI * hertz / Rate;
                float syllables = Mathf.Max(0f, Mathf.Sin(time * 27f + Mathf.Sin(time * 5f)));
                float vowel = 0.5f + 0.5f * Mathf.Sin(time * 13f);
                float buzz = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 3f) * vowel + 0.3f * Mathf.Sin(phase * 6f) * (1f - vowel);
                float fade = Mathf.Clamp01((1.1f - time) * 6f);
                data[i] = buzz * syllables * fade * 0.35f;
            }

            return Finish("Murmur", data);
        }

        private AudioClip MakeAmbience()
        {
            // Whole numbers of cycles, so the loop has no click.
            const int Seconds = 8;
            float[] data = new float[Seconds * Rate];
            for (int i = 0; i < data.Length; i++)
            {
                float angle = 2f * Mathf.PI * i / data.Length;
                float hum = Mathf.Sin(angle * 50f * Seconds) * 0.5f + Mathf.Sin(angle * 75f * Seconds) * 0.25f;
                float swell = 0.6f + 0.4f * Mathf.Sin(angle * 2f);
                float whine = Mathf.Sin(angle * 311f * Seconds) * 0.025f * (0.5f + 0.5f * Mathf.Sin(angle * 3f));
                data[i] = (hum * swell + whine) * 0.35f;
            }

            return Finish("Ambience", data);
        }

        private float White()
        {
            return (float)(random.NextDouble() * 2.0 - 1.0);
        }

        private static AudioClip Finish(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i], -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
