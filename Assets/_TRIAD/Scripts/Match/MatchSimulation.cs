using System;
using System.Collections.Generic;

namespace Triad.Core
{
    /// <summary>
    /// The complete authoritative match. Unity (and later the network layer) sends it
    /// requests and listens to its events; nothing outside may change its state.
    /// </summary>
    public sealed class MatchSimulation
    {
        private readonly GameConfig config;

        public MatchSimulation(GameConfig config, int seed)
        {
            this.config = config;
            Random = new Random(seed);
            Roster = new Roster();
            Match = new MatchController(config.match);
            Combat = new CombatSystem(config.combat, Roster);
            Disguises = new DisguiseSystem(config.disguise, Roster, Random);
            Scores = new ScoreSystem(config.scoring);
            Encounters = new EncounterTracker(config.scoring);
            Objectives = new ObjectiveTracker();
            Abilities = new AbilitySystem(config.abilities);

            Match.StateChanged += OnStateChanged;
            Combat.Damaged += OnDamaged;
            Combat.Eliminated += OnEliminated;
        }

        public event Action<Combatant> Respawned;
        public event Action<Combatant> Left;
        public event Action<MatchResult> Finished;

        public float Now { get; private set; }
        public float LastEliminationAt { get; private set; }
        public Random Random { get; }
        public Roster Roster { get; }
        public MatchController Match { get; }
        public CombatSystem Combat { get; }
        public DisguiseSystem Disguises { get; }
        public ScoreSystem Scores { get; }
        public EncounterTracker Encounters { get; }
        public ObjectiveTracker Objectives { get; }
        public AbilitySystem Abilities { get; }
        public MatchResult Result { get; private set; }

        public Combatant Join(int id, string name, Faction faction, bool isBot)
        {
            Combatant combatant = new Combatant(id, name, faction, isBot, config.combat.maxHealth);
            Roster.Add(combatant);
            return combatant;
        }

        /// <summary>Disconnect cleanup. Points already earned stay with the team.</summary>
        public bool Leave(int id)
        {
            Combatant combatant = Roster.Find(id);
            if (combatant == null)
            {
                return false;
            }

            Disguises.Drop(combatant);
            Encounters.Forget(id);
            Abilities.Forget(id);
            Combat.ForgetDamageTo(id);
            Roster.Remove(id);
            if (Left != null)
            {
                Left(combatant);
            }

            return true;
        }

        public void Tick(float deltaTime)
        {
            Now += deltaTime;
            if (Match.CombatEnabled)
            {
                TrackTimeAlive(deltaTime);
                Combat.Regenerate(deltaTime, Now);
                Disguises.Tick(Now);
                RespawnDue();
            }

            // Last, so everything above ran in the state this frame started in.
            Match.Tick(deltaTime);
        }

        public AttackResult TryAttack(int attackerId, int targetId, float distance, bool fromBehind)
        {
            return Combat.TryAttack(attackerId, targetId, distance, fromBehind, Match.CombatEnabled, Now);
        }

        public bool TryUseAbility(int id, AbilityId ability)
        {
            return Match.CombatEnabled && Abilities.TryActivate(Roster.Find(id), ability, Now);
        }

        public bool TryCompleteObjective(int id, int stationId)
        {
            Combatant combatant = Roster.Find(id);
            if (combatant == null || !combatant.IsAlive || !Match.CombatEnabled)
            {
                return false;
            }

            if (!Objectives.TryComplete(stationId, combatant.Faction))
            {
                return false;
            }

            combatant.Stats.Objectives++;
            Scores.TryAward("objective:" + stationId + ":" + (int)combatant.Faction, ScoreReason.Objective, combatant);
            return true;
        }

        /// <summary>
        /// A Hider's scan located a Mimic. Pays once per Hider for each life of that Mimic.
        /// </summary>
        public bool ReportDetection(int hiderId, int mimicId)
        {
            Combatant hider = Roster.Find(hiderId);
            Combatant mimic = Roster.Find(mimicId);
            if (hider == null || mimic == null || !mimic.IsAlive || !Match.CombatEnabled)
            {
                return false;
            }

            if (hider.Faction != Faction.Hiders || mimic.Faction != Faction.Mimics)
            {
                return false;
            }

            string key = "detect:" + hiderId + ":" + mimicId + ":" + mimic.Life;
            if (!Scores.TryAward(key, ScoreReason.MimicDetection, hider))
            {
                return false;
            }

            hider.Stats.Detections++;
            return true;
        }

        /// <summary>
        /// Feeds the encounter tracker. A Seeker near an unexposed Mimic scores nothing: the
        /// pop-up would tell them that the "teammate" beside them is a Mimic.
        /// </summary>
        public void ObservePair(int preyId, int predatorId, float distance, bool inSight)
        {
            Combatant prey = Roster.Find(preyId);
            Combatant predator = Roster.Find(predatorId);
            if (prey == null || predator == null || !Match.CombatEnabled)
            {
                return;
            }

            if (!prey.IsAlive || !predator.IsAlive)
            {
                Encounters.Cancel(preyId, predatorId);
                return;
            }

            bool hidden = predator.FactionSeenBy(prey.Faction) != predator.Faction && Now >= predator.ExposedUntil;
            if (hidden && !Encounters.IsOpen(preyId, predatorId))
            {
                return;
            }

            EncounterOutcome outcome = Encounters.Observe(preyId, predatorId, distance, inSight, Now, out int serial);
            if (outcome == EncounterOutcome.None)
            {
                return;
            }

            bool escaped = outcome == EncounterOutcome.Escaped;
            if (escaped)
            {
                prey.Stats.Escapes++;
            }

            string key = "encounter:" + preyId + ":" + predatorId + ":" + serial;
            Scores.TryAward(key, escaped ? ScoreReason.EscapePredator : ScoreReason.SurviveEncounter, prey);
        }

        private void TrackTimeAlive(float deltaTime)
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                if (Roster.At(i).IsAlive)
                {
                    Roster.At(i).Stats.SecondsAlive += deltaTime;
                }
            }
        }

        private void OnDamaged(Combatant attacker, Combatant victim, float amount)
        {
            // The appearance does not change, but the act does not survive violence.
            if (attacker.Faction == Faction.Mimics)
            {
                attacker.ExposedUntil = Now + config.disguise.exposedSeconds;
                Disguises.Crack(attacker, Now);
            }

            Disguises.Crack(victim, Now);
        }

        private void OnEliminated(Combatant attacker, Combatant victim, List<Combatant> helpers)
        {
            LastEliminationAt = Now;
            attacker.Stats.Eliminations++;
            victim.Stats.TimesEliminated++;
            Encounters.Forget(victim.Id);
            Disguises.Drop(victim);

            string life = victim.Id + ":" + victim.Life;
            Scores.TryAward("elimination:" + life, ScoreReason.Elimination, attacker);
            foreach (Combatant helper in helpers)
            {
                if (Scores.TryAward("assist:" + helper.Id + ":" + life, ScoreReason.Assist, helper))
                {
                    helper.Stats.Assists++;
                }
            }

            ScheduleRespawn(victim);
        }

        /// <summary>
        /// Being wiped out must not decide the match, so a team with nobody left
        /// returns sooner instead of sitting out.
        /// </summary>
        private void ScheduleRespawn(Combatant victim)
        {
            victim.RespawnAt = Now + config.match.respawnSeconds;
            if (Roster.CountAlive(victim.Faction) > 0)
            {
                return;
            }

            float soonest = Now + config.match.teamWipeRespawnSeconds;
            for (int i = 0; i < Roster.Count; i++)
            {
                Combatant member = Roster.At(i);
                if (member.Faction == victim.Faction && member.RespawnAt > soonest)
                {
                    member.RespawnAt = soonest;
                }
            }
        }

        private void RespawnDue()
        {
            for (int i = 0; i < Roster.Count; i++)
            {
                Combatant combatant = Roster.At(i);
                if (!combatant.IsAlive && Now >= combatant.RespawnAt)
                {
                    combatant.IsAlive = true;
                    combatant.Health = combatant.MaxHealth;
                    combatant.Life++;
                    combatant.SpawnProtectedUntil = Now + config.match.spawnProtectionSeconds;
                    if (Respawned != null)
                    {
                        Respawned(combatant);
                    }
                }
            }
        }

        private void OnStateChanged(MatchState state)
        {
            if (state == MatchState.Preparation)
            {
                Disguises.EnsureIdentities(Now);
            }

            if (state == MatchState.ActiveMatch)
            {
                LastEliminationAt = Now;
            }

            if (state != MatchState.MatchFinished)
            {
                return;
            }

            for (int i = 0; i < Roster.Count; i++)
            {
                Combatant combatant = Roster.At(i);
                if (combatant.IsAlive && combatant.Life == 1)
                {
                    Scores.TryAward("survival:" + combatant.Id, ScoreReason.RoundSurvival, combatant);
                }
            }

            Scores.Lock();
            Result = Scores.BuildResult();
            if (Finished != null)
            {
                Finished(Result);
            }
        }
    }
}
