using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>
    /// Validates every attack in the game. Runs on the server once networking lands;
    /// clients may only ask, never decide.
    /// </summary>
    public sealed class CombatSystem
    {
        public const int NoTarget = -1;

        private readonly CombatConfig config;
        private readonly Roster roster;
        private readonly Dictionary<int, List<DamageRecord>> recentDamage = new Dictionary<int, List<DamageRecord>>();

        public CombatSystem(CombatConfig config, Roster roster)
        {
            this.config = config;
            this.roster = roster;
        }

        /// <summary>Attacker, victim, damage.</summary>
        public event Action<Combatant, Combatant, float> Damaged;

        /// <summary>Attacker, victim, teammates who helped.</summary>
        public event Action<Combatant, Combatant, List<Combatant>> Eliminated;

        /// <summary>
        /// Resolves one swing. Pass NoTarget for a swing that touched nobody.
        /// Any accepted swing uses the cooldown, including misses and wrong targets.
        /// </summary>
        public AttackResult TryAttack(int attackerId, int targetId, float distance, bool fromBehind, bool combatEnabled, float now)
        {
            Combatant attacker = roster.Find(attackerId);
            if (attacker == null || !attacker.IsAlive)
            {
                return Reject(AttackOutcome.AttackerUnavailable);
            }

            if (!combatEnabled)
            {
                return Reject(AttackOutcome.CombatDisabled);
            }

            if (now < attacker.NextAttackAt)
            {
                return Reject(AttackOutcome.OnCooldown);
            }

            attacker.NextAttackAt = now + config.attackCooldown;

            if (targetId == NoTarget)
            {
                return Reject(AttackOutcome.Missed);
            }

            if (targetId == attackerId)
            {
                return Reject(AttackOutcome.SelfHit);
            }

            Combatant target = roster.Find(targetId);
            if (target == null || !target.IsAlive)
            {
                return Reject(AttackOutcome.TargetUnavailable);
            }

            if (distance > config.attackRange + config.rangeTolerance)
            {
                return Reject(AttackOutcome.OutOfRange);
            }

            if (attacker.Faction == target.Faction)
            {
                return Reject(AttackOutcome.FriendlyFire);
            }

            if (!FactionRelations.CanEliminate(attacker.Faction, target.Faction))
            {
                return Reject(AttackOutcome.WrongFaction);
            }

            if (now < target.SpawnProtectedUntil)
            {
                return Reject(AttackOutcome.SpawnProtected);
            }

            return ApplyDamage(attacker, target, fromBehind ? config.ambushDamage : config.frontDamage, now);
        }

        public void Regenerate(float deltaTime, float now)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                Combatant combatant = roster.At(i);
                bool hurt = combatant.IsAlive && combatant.Health < combatant.MaxHealth;
                if (hurt && now - combatant.LastDamagedAt >= config.healthRegenDelay)
                {
                    combatant.Health = Math.Min(combatant.MaxHealth, combatant.Health + config.healthRegenPerSecond * deltaTime);
                }
            }
        }

        public void ForgetDamageTo(int victimId)
        {
            recentDamage.Remove(victimId);
        }

        private AttackResult ApplyDamage(Combatant attacker, Combatant target, float amount, float now)
        {
            float dealt = Math.Min(target.Health, amount);
            target.Health -= dealt;
            target.LastDamagedAt = now;
            RecordDamage(attacker.Id, target.Id, now);

            if (Damaged != null)
            {
                Damaged(attacker, target, dealt);
            }

            if (target.Health > 0f)
            {
                return new AttackResult(AttackOutcome.Damaged, dealt);
            }

            target.IsAlive = false;
            List<Combatant> helpers = FindHelpers(attacker, target, now);
            ForgetDamageTo(target.Id);
            if (Eliminated != null)
            {
                Eliminated(attacker, target, helpers);
            }

            return new AttackResult(AttackOutcome.Eliminated, dealt);
        }

        private void RecordDamage(int attackerId, int victimId, float now)
        {
            if (!recentDamage.TryGetValue(victimId, out List<DamageRecord> records))
            {
                records = new List<DamageRecord>();
                recentDamage.Add(victimId, records);
            }

            records.Add(new DamageRecord(attackerId, now));
        }

        private List<Combatant> FindHelpers(Combatant attacker, Combatant victim, float now)
        {
            List<Combatant> helpers = new List<Combatant>();
            if (!recentDamage.TryGetValue(victim.Id, out List<DamageRecord> records))
            {
                return helpers;
            }

            foreach (DamageRecord record in records)
            {
                if (record.AttackerId == attacker.Id || now - record.Time > config.assistWindowSeconds)
                {
                    continue;
                }

                Combatant helper = roster.Find(record.AttackerId);
                if (helper != null && !helpers.Contains(helper))
                {
                    helpers.Add(helper);
                }
            }

            return helpers;
        }

        private static AttackResult Reject(AttackOutcome outcome)
        {
            return new AttackResult(outcome, 0f);
        }

        private readonly struct DamageRecord
        {
            public DamageRecord(int attackerId, float time)
            {
                AttackerId = attackerId;
                Time = time;
            }

            public int AttackerId { get; }
            public float Time { get; }
        }
    }
}
