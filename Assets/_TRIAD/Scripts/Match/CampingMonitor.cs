using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>Anti-camping: reports players who stay in one spot for too long.</summary>
    public sealed class CampingMonitor
    {
        private readonly PacingConfig config;
        private readonly Dictionary<int, Anchor> anchors = new Dictionary<int, Anchor>();

        public CampingMonitor(PacingConfig config)
        {
            this.config = config;
        }

        /// <summary>Returns true at the moment a player should be exposed.</summary>
        public bool Observe(int id, float x, float y, float z, float now)
        {
            if (!anchors.TryGetValue(id, out Anchor anchor))
            {
                anchors.Add(id, new Anchor(x, y, z, now));
                return false;
            }

            float dx = x - anchor.X;
            float dy = y - anchor.Y;
            float dz = z - anchor.Z;
            if (dx * dx + dy * dy + dz * dz > config.campRadius * config.campRadius)
            {
                anchors[id] = new Anchor(x, y, z, now);
                return false;
            }

            if (now - anchor.Since < config.campSeconds)
            {
                return false;
            }

            anchors[id] = new Anchor(anchor.X, anchor.Y, anchor.Z, now);
            return true;
        }

        public void Forget(int id)
        {
            anchors.Remove(id);
        }

        private readonly struct Anchor
        {
            public Anchor(float x, float y, float z, float since)
            {
                X = x;
                Y = y;
                Z = z;
                Since = since;
            }

            public float X { get; }
            public float Y { get; }
            public float Z { get; }
            public float Since { get; }
        }
    }
}
