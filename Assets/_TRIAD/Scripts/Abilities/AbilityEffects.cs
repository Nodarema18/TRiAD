using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// World effects of abilities. AbilitySystem has already checked ownership and
    /// cooldown before any effect runs.
    /// </summary>
    public sealed class AbilityEffects
    {
        private readonly MatchRuntime runtime;

        public AbilityEffects(MatchRuntime runtime)
        {
            this.runtime = runtime;
        }

        public bool TryUse(TriadCharacter user, AbilityId ability)
        {
            if (ability == AbilityId.Disguise)
            {
                return UseDisguise(user);
            }

            if (!runtime.Simulation.TryUseAbility(user.Id, ability))
            {
                return false;
            }

            switch (ability)
            {
                case AbilityId.MimicDetector:
                    Scan(user);
                    break;
                case AbilityId.Decoy:
                    DropDecoy(user);
                    break;
                case AbilityId.SearchPulse:
                    Pulse(user);
                    break;
                case AbilityId.SprintBoost:
                    user.Boost(runtime.Config.abilities.sprintBoostSeconds);
                    break;
                case AbilityId.VoiceLine:
                    runtime.Voices.SpeakAny(user);
                    break;
            }

            return true;
        }

        private bool UseDisguise(TriadCharacter user)
        {
            TriadCharacter model = FindSeekerInSight(user);
            if (model == null)
            {
                Tell(user, "NO SEEKER IN SIGHT TO COPY");
                return false;
            }

            if (!runtime.Simulation.TryUseAbility(user.Id, AbilityId.Disguise))
            {
                return false;
            }

            runtime.Simulation.Disguises.TryBegin(user.Id, model.Id, runtime.Simulation.Now);
            Tell(user, "SEEKERS NOW SEE YOU AS " + model.State.Name);
            return true;
        }

        private TriadCharacter FindSeekerInSight(TriadCharacter user)
        {
            TriadCharacter best = null;
            float bestDistance = runtime.Config.abilities.disguiseRange;
            foreach (TriadCharacter candidate in runtime.Characters)
            {
                if (!candidate.IsAlive || candidate.State.Faction != Faction.Seekers)
                {
                    continue;
                }

                float distance = Vector3.Distance(user.Position, candidate.Position);
                if (distance < bestDistance && HitDetection.HasLineOfSight(user.EyePosition, candidate.ChestPosition))
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// Reports how much Mimic activity is near, through walls, but never who or where.
        /// Locating a Mimic pays the detection bonus.
        /// </summary>
        private void Scan(TriadCharacter user)
        {
            AbilityConfig config = runtime.Config.abilities;
            float signal = 0f;
            foreach (TriadCharacter other in runtime.Characters)
            {
                float distance = Vector3.Distance(user.Position, other.Position);
                if (other.IsAlive && other.State.Faction == Faction.Mimics && distance <= config.detectorRadius)
                {
                    signal += 1f - 0.5f * distance / config.detectorRadius;
                    runtime.Simulation.ReportDetection(user.Id, other.Id);
                }
            }

            if (signal <= 0f && runtime.Simulation.Random.NextDouble() < config.detectorFalsePositive)
            {
                signal = 0.55f;
            }

            user.PlaySound(runtime.Sounds.Pulse, 0.5f, 1.4f);
            if (signal <= 0f)
            {
                Tell(user, "SCAN: NO UNUSUAL ACTIVITY");
            }
            else
            {
                Tell(user, signal < 0.75f ? "SCAN: FAINT ACTIVITY NEARBY" : "SCAN: STRONG ACTIVITY NEARBY");
            }
        }

        private void DropDecoy(TriadCharacter user)
        {
            GameObject instance = PrimitiveFactory.Create(
                PrimitiveType.Cylinder, "Decoy", runtime.transform, user.Position + Vector3.up * 0.08f,
                new Vector3(0.3f, 0.06f, 0.3f), MaterialLibrary.Glow(FactionStyle.ColorOf(Faction.Hiders) * 0.5f), false);
            instance.AddComponent<DecoyEmitter>().Configure(runtime, runtime.Config.abilities.decoySeconds);
        }

        private void Pulse(TriadCharacter user)
        {
            AbilityConfig config = runtime.Config.abilities;
            user.PlaySound(runtime.Sounds.Pulse, 0.9f, 1f);
            runtime.MakeNoise(user.Position, 12f, user.Id);
            int found = 0;
            foreach (TriadCharacter other in runtime.Characters)
            {
                float distance = Vector3.Distance(user.Position, other.Position);
                if (other.IsAlive && other.State.Faction == Faction.Hiders && distance <= config.pulseRadius)
                {
                    other.Reveal(Faction.Seekers, config.pulseRevealSeconds);
                    found++;
                }
            }

            Tell(user, found == 0 ? "PULSE: NOTHING" : "PULSE: " + found + " FOUND");
        }

        private void Tell(TriadCharacter user, string message)
        {
            if (user.IsLocal)
            {
                runtime.Announce(message);
            }
        }
    }
}
