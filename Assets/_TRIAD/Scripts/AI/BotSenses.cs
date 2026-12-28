using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// What a bot can see and what it believes about it. Bots get a view cone, a range
    /// and walls. Everyone is judged by how they look to this bot's faction, so a Seeker bot
    /// takes Mimics for teammates until it has noticed enough tells.
    /// </summary>
    public sealed class BotSenses
    {
        private readonly TriadCharacter self;
        private readonly AiConfig config;
        private readonly List<Sighting> sightings = new List<Sighting>();

        public BotSenses(TriadCharacter self)
        {
            this.self = self;
            config = self.Runtime.Config.ai;
            Suspicion = new SuspicionMemory(config);
        }

        public SuspicionMemory Suspicion { get; }

        public IList<Sighting> Sightings
        {
            get { return sightings; }
        }

        public void Refresh()
        {
            sightings.Clear();
            foreach (TriadCharacter other in self.Runtime.Characters)
            {
                if (other == self || !other.IsAlive || !CanSee(other))
                {
                    continue;
                }

                Faction believed = Suspicion.Believe(self.State.Faction, other.State);
                float distance = Vector3.Distance(self.Position, other.Position);
                sightings.Add(new Sighting(other.Id, believed, distance, IsIsolated(other)));
            }
        }

        public bool CanSee(TriadCharacter other)
        {
            Vector3 offset = other.Position - self.Position;
            float distance = offset.magnitude;
            if (other.IsRevealedTo(self.State.Faction) && distance <= config.sightRange)
            {
                return true;
            }

            float range = config.sightRange * (other.Motor.IsCrouching ? config.crouchVisibility : 1f);
            if (distance > range)
            {
                return false;
            }

            offset.y = 0f;
            bool inView = Vector3.Angle(self.transform.forward, offset) <= config.sightAngle * 0.5f;
            if (!inView && distance > config.awarenessRadius)
            {
                return false;
            }

            return HitDetection.HasLineOfSight(self.EyePosition, other.ChestPosition);
        }

        /// <summary>No visible teammate of theirs nearby, judged by appearance.</summary>
        private bool IsIsolated(TriadCharacter other)
        {
            foreach (TriadCharacter companion in self.Runtime.Characters)
            {
                if (companion == other || companion == self || !companion.IsAlive)
                {
                    continue;
                }

                bool sameTeam = companion.State.FactionSeenBy(self.State.Faction) == other.State.FactionSeenBy(self.State.Faction);
                if (sameTeam && Vector3.Distance(companion.Position, other.Position) < config.isolationRadius)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
