using System;

namespace Triad.Core
{
    /// <summary>One moment of watched behaviour.</summary>
    public readonly struct MovementSample
    {
        public MovementSample(float speed, bool crouching, float yaw)
        {
            Speed = speed;
            Crouching = crouching;
            Yaw = yaw;
        }

        public float Speed { get; }
        public bool Crouching { get; }
        /// <summary>Facing direction in degrees.</summary>
        public float Yaw { get; }
    }

    /// <summary>
    /// Ring buffer of what a Mimic saw a Seeker do. Reading it with a delay gives
    /// imitation that trails the original slightly, as a person copying would.
    /// </summary>
    public sealed class ObservationBuffer
    {
        private readonly MovementSample[] samples;
        private int next;

        public ObservationBuffer(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            samples = new MovementSample[capacity];
        }

        public int Count { get; private set; }

        public void Record(MovementSample sample)
        {
            samples[next] = sample;
            next = (next + 1) % samples.Length;
            Count = Math.Min(Count + 1, samples.Length);
        }

        /// <summary>The sample from N records ago, clamped to the oldest one held.</summary>
        public bool TryReadDelayed(int samplesAgo, out MovementSample sample)
        {
            if (Count == 0)
            {
                sample = default(MovementSample);
                return false;
            }

            int age = Math.Max(0, Math.Min(samplesAgo, Count - 1));
            int index = (next - 1 - age + samples.Length * 2) % samples.Length;
            sample = samples[index];
            return true;
        }

        public void Clear()
        {
            Count = 0;
            next = 0;
        }
    }
}
