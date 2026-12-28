using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>
    /// One bot's private suspicions. Seeker bots are fooled by Mimics just like people:
    /// they work out who is a Mimic from what they witness, not from game state.
    /// </summary>
    public sealed class SuspicionMemory
    {
        private readonly AiConfig config;
        private readonly Dictionary<int, float> levels = new Dictionary<int, float>();

        public SuspicionMemory(AiConfig config)
        {
            this.config = config;
        }

        public float LevelOf(int id)
        {
            return levels.TryGetValue(id, out float level) ? level : 0f;
        }

        public void Raise(int id, float amount)
        {
            // Capped a little above the threshold so certainty fades in reasonable time.
            levels[id] = Math.Min(config.suspicionThreshold * 1.5f, LevelOf(id) + amount);
        }

        public bool IsConvinced(int id)
        {
            return LevelOf(id) >= config.suspicionThreshold;
        }

        public void Tick(float deltaTime)
        {
            List<int> ids = new List<int>(levels.Keys);
            foreach (int id in ids)
            {
                float next = levels[id] - config.suspicionDecayPerSecond * deltaTime;
                if (next <= 0f)
                {
                    levels.Remove(id);
                }
                else
                {
                    levels[id] = next;
                }
            }
        }

        /// <summary>What this bot thinks the other is, given only fair information.</summary>
        public Faction Believe(Faction self, Combatant other)
        {
            Faction seen = other.FactionSeenBy(self);
            bool deceived = seen != other.Faction;
            return deceived && IsConvinced(other.Id) ? other.Faction : seen;
        }

        public void Clear()
        {
            levels.Clear();
        }
    }
}
