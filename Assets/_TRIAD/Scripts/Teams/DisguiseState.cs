using System;

namespace Triad.Core
{
    /// <summary>
    /// The Seeker identity a Mimic wears in Seeker eyes. Cosmetic only: it never touches
    /// Combatant.Faction, and other factions never see it.
    /// </summary>
    public sealed class DisguiseState
    {
        /// <summary>True once an identity has been assigned.</summary>
        public bool IsActive { get; private set; }

        /// <summary>True when the Mimic picked this identity itself, by copying someone it saw.</summary>
        public bool IsChosen { get; private set; }

        public int CopiedId { get; private set; }
        public string CopiedName { get; private set; }
        public float StartedAt { get; private set; }

        internal void Begin(int copiedId, string copiedName, bool chosen, float now)
        {
            IsActive = true;
            IsChosen = chosen;
            CopiedId = copiedId;
            CopiedName = copiedName;
            StartedAt = now;
        }

        /// <summary>Jumps straight to full Identity Crisis.</summary>
        internal void Crack(float now, DisguiseConfig config)
        {
            IsChosen = false;
            StartedAt = Math.Min(StartedAt, now - config.crisisFullSeconds);
        }

        internal void End()
        {
            IsActive = false;
            IsChosen = false;
            CopiedId = 0;
            CopiedName = null;
        }

        public float HeldFor(float now)
        {
            return IsActive ? Math.Max(0f, now - StartedAt) : 0f;
        }

        /// <summary>Identity Crisis strength: 0 is a stable disguise, 1 is fully unstable.</summary>
        public float Instability(float now, DisguiseConfig config)
        {
            if (!IsActive)
            {
                return 0f;
            }

            float span = Math.Max(0.01f, config.crisisFullSeconds - config.crisisOnsetSeconds);
            float raw = (HeldFor(now) - config.crisisOnsetSeconds) / span;
            return Math.Max(0f, Math.Min(1f, raw));
        }
    }
}
