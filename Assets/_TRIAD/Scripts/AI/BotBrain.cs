using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Runs one bot: senses, asks BotDecision for a state, then acts it out. Bots use
    /// the same requests as people, so every rule applies to them as well.
    /// </summary>
    public sealed class BotBrain : MonoBehaviour
    {
        private const float SampleInterval = 0.1f;

        private TriadCharacter self;
        private BotMotor motor;
        private BotSenses senses;
        private MimicPersonalityProfile personality;
        private AiConfig config;
        private readonly ObservationBuffer observed = new ObservationBuffer(40);

        private float stateStarted;
        private float nextSense;
        private float nextSample;
        private float nextVoice;
        private float lastHurtHealth;
        private float hurtAt = -100f;
        private int life = 1;

        private int preyId = TargetSelector.None;
        private Vector3 preyLastSeen;
        private float preySeenAt = -100f;
        private bool preyVisible;
        private bool preyIsolated;

        private int threatId = TargetSelector.None;
        private Vector3 threatLastSeen;
        private float threatSeenAt = -100f;
        private bool threatVisible;

        private bool heardNoise;
        private Vector3 noisePosition;

        private Vector3 goal;
        private bool hasGoal;
        private float goalSetAt;
        private float dwellUntil;
        private ObjectiveStation station;
        private float strikeReadyAt = float.MaxValue;
        private Vector3 formationOffset;

        public BotState State { get; private set; }

        private float Now
        {
            get { return self.Runtime.Simulation.Now; }
        }

        public void Configure(TriadCharacter character, BotMotor botMotor, MimicPersonalityProfile profile)
        {
            self = character;
            motor = botMotor;
            personality = profile;
            config = character.Runtime.Config.ai;
            senses = new BotSenses(character);
            lastHurtHealth = character.State.Health;
            nextVoice = Random.Range(8f, 25f);
            self.Runtime.NoiseMade += OnNoise;
            self.Runtime.TellShown += OnTell;
            self.Runtime.MimicStruck += OnMimicStruck;
        }

        /// <summary>Stands still and only looks around. Used by the developer scenario.</summary>
        public bool Held { get; set; }

        /// <summary>When set, patrols only go to this character. Developer scenario only.</summary>
        public Transform PatrolAnchor { get; set; }

        private void OnDestroy()
        {
            if (self != null && self.Runtime != null)
            {
                self.Runtime.NoiseMade -= OnNoise;
                self.Runtime.TellShown -= OnTell;
                self.Runtime.MimicStruck -= OnMimicStruck;
            }
        }

        private void Update()
        {
            if (self == null || !self.IsAlive)
            {
                return;
            }

            if (self.State.Life != life)
            {
                life = self.State.Life;
                Forget();
            }

            TrackDamage();
            if (Now >= nextSense)
            {
                nextSense = Now + config.senseInterval;
                senses.Suspicion.Tick(config.senseInterval);
                senses.Refresh();
                UpdateThreat();
                UpdatePrey();
                Decide();
            }

            RecordPrey();
            if (Held)
            {
                motor.Stop(false);
                return;
            }

            Act();
        }

        private void Forget()
        {
            preyId = TargetSelector.None;
            threatId = TargetSelector.None;
            preySeenAt = -100f;
            threatSeenAt = -100f;
            preyVisible = false;
            threatVisible = false;
            heardNoise = false;
            hasGoal = false;
            station = null;
            observed.Clear();
            lastHurtHealth = self.State.Health;
            Enter(BotState.Patrol);
        }

        private void TrackDamage()
        {
            if (self.State.Health < lastHurtHealth - 1f)
            {
                hurtAt = Now;
            }

            lastHurtHealth = self.State.Health;
        }

        private void UpdateThreat()
        {
            int seen = TargetSelector.SelectThreat(self.State.Faction, senses.Sightings);
            threatVisible = seen != TargetSelector.None;
            if (threatVisible)
            {
                threatId = seen;
                threatSeenAt = Now;
                threatLastSeen = self.Runtime.Find(seen).Position;
            }
        }

        private void UpdatePrey()
        {
            int seen = TargetSelector.SelectPrey(self.State.Faction, senses.Sightings, preyId);
            preyVisible = seen != TargetSelector.None;
            if (!preyVisible)
            {
                TriadCharacter remembered = self.Runtime.Find(preyId);
                if (remembered == null || !remembered.IsAlive || Now - preySeenAt > config.loseTargetSeconds)
                {
                    preyId = TargetSelector.None;
                }

                return;
            }

            if (seen != preyId)
            {
                preyId = seen;
                observed.Clear();
                strikeReadyAt = float.MaxValue;
            }

            preySeenAt = Now;
            preyLastSeen = self.Runtime.Find(seen).Position;
            foreach (Sighting sighting in senses.Sightings)
            {
                if (sighting.Id == seen)
                {
                    preyIsolated = sighting.Isolated;
                }
            }
        }

        private void Decide()
        {
            BotContext context = new BotContext
            {
                Self = self.State.Faction,
                Current = State,
                SecondsInState = Now - stateStarted,
                CombatEnabled = self.Runtime.Simulation.Match.CombatEnabled,
                ThreatVisible = threatVisible,
                ThreatDistance = Vector3.Distance(self.Position, threatLastSeen),
                SecondsSinceThreat = Now - threatSeenAt,
                HasPrey = preyId != TargetSelector.None,
                PreyVisible = preyVisible,
                PreyIsolated = preyIsolated,
                PreyDistance = Vector3.Distance(self.Position, preyLastSeen),
                SecondsSincePrey = Now - preySeenAt,
                HeardNoise = heardNoise,
                Disguised = self.State.Disguise.IsChosen,
                DisguiseHeld = self.State.Disguise.HeldFor(Now),
                RecentlyHurt = Now - hurtAt < 6f,
                Personality = personality
            };

            BotState next = BotDecision.Decide(context, config);
            if (next != State)
            {
                Enter(next);
            }
        }

        private void Enter(BotState next)
        {
            bool wasBlending = State == BotState.Follow || State == BotState.Imitate;
            State = next;
            stateStarted = Now;
            hasGoal = false;
            station = null;
            strikeReadyAt = float.MaxValue;
            motor.LimitSpeed(float.MaxValue);
            motor.FaceMovement();

            if (next == BotState.Follow || next == BotState.Imitate)
            {
                if (wasBlending)
                {
                    return;
                }

                float angle = Random.Range(110f, 250f);
                formationOffset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * personality.followDistance;
            }
            else if (next == BotState.Escape)
            {
                UseEscapeAbility();
            }
        }

        private void Act()
        {
            switch (State)
            {
                case BotState.Idle:
                    motor.Stop(false);
                    break;
                case BotState.Patrol:
                    Patrol();
                    break;
                case BotState.Observe:
                    Observe();
                    break;
                case BotState.Follow:
                case BotState.Imitate:
                    BlendIn();
                    break;
                case BotState.Investigate:
                    Investigate();
                    break;
                case BotState.Hunt:
                    Hunt();
                    break;
                case BotState.Ambush:
                    Ambush();
                    break;
                case BotState.Escape:
                    Escape();
                    break;
                case BotState.Recover:
                    motor.Stop(true);
                    break;
            }
        }

        // ---------- States ----------

        private void Patrol()
        {
            if (!hasGoal || Now - goalSetAt > 30f)
            {
                ChoosePatrolGoal();
            }

            motor.MoveTo(goal, false, false);
            if (!motor.HasArrived || Now - goalSetAt < 0.5f)
            {
                return;
            }

            if (dwellUntil < goalSetAt)
            {
                float dwell = station != null ? self.Runtime.Config.pacing.objectiveHoldSeconds + 0.5f : Random.Range(1f, 3.5f);
                dwellUntil = Now + dwell;
                Chatter(VoiceTopic.Search);
            }

            if (Now < dwellUntil)
            {
                LookAround();
                return;
            }

            if (station != null)
            {
                self.Runtime.CompleteObjective(self, station.StationId);
            }

            TryUsePatrolAbility();
            motor.FaceMovement();
            hasGoal = false;
        }

        private void ChoosePatrolGoal()
        {
            hasGoal = true;
            goalSetAt = Now;
            dwellUntil = 0f;
            if (PatrolAnchor != null)
            {
                station = null;
                goal = PatrolAnchor.position + PatrolAnchor.forward * 2.5f;
                return;
            }

            station = Random.value < 0.35f ? self.Runtime.Level.RandomOpenStation(self) : null;
            goal = station != null ? station.StandPoint : self.Runtime.Level.RandomPoint();
        }

        private void LookAround()
        {
            float angle = Mathf.Sin((Now + self.Id) * 0.9f) * 70f;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * (station != null ? station.transform.forward * -1f : Vector3.forward);
            motor.FaceTowards(self.Position + direction);
        }

        /// <summary>Mimic without a role yet: keep a distance, watch, then copy the identity.</summary>
        private void Observe()
        {
            float distance = Vector3.Distance(self.Position, preyLastSeen);
            if (distance > personality.observeDistance + 2f || !preyVisible)
            {
                motor.FaceMovement();
                motor.MoveTo(preyLastSeen, false, personality.movesQuietly);
            }
            else
            {
                motor.Stop(personality.movesQuietly);
                motor.FaceTowards(preyLastSeen);
            }

            bool ready = !self.State.Disguise.IsChosen && Now - stateStarted >= personality.observeSeconds;
            if (ready && preyVisible)
            {
                self.Runtime.UseAbility(self, AbilityId.Disguise);
            }
        }

        /// <summary>Mimic in role: move like part of the group, slightly behind the beat.</summary>
        private void BlendIn()
        {
            TriadCharacter prey = self.Runtime.Find(preyId);
            if (prey == null)
            {
                return;
            }

            bool close = Vector3.Distance(self.Position, preyLastSeen) <= personality.followDistance + 1.5f;
            int delay = 6 + self.Id % 4;
            bool hasSample = observed.TryReadDelayed(delay, out MovementSample sample);
            bool preyStopped = hasSample && sample.Speed < 0.4f;

            if (close && preyStopped)
            {
                // Stop when they stop and look roughly where they look, but not exactly.
                motor.Stop(sample.Crouching);
                float wander = Mathf.Sin(Now * 0.6f + self.Id) * 35f;
                Vector3 direction = Quaternion.Euler(0f, sample.Yaw + wander, 0f) * Vector3.forward;
                motor.FaceTowards(self.Position + direction);
                Chatter(VoiceTopic.Search);
                return;
            }

            motor.FaceMovement();
            bool crouch = (close && hasSample && sample.Crouching) || (personality.movesQuietly && !close);
            bool sprint = !close && hasSample && sample.Speed > self.Runtime.Config.movement.walkSpeed + 0.5f;
            motor.LimitSpeed(close && hasSample ? Mathf.Max(1.2f, sample.Speed * 1.05f) : float.MaxValue);
            motor.MoveTo(preyLastSeen + formationOffset, sprint, crouch);
            Chatter(VoiceTopic.Lead);
        }

        private void Investigate()
        {
            if (!hasGoal)
            {
                goal = noisePosition;
                hasGoal = true;
                goalSetAt = Now;
                dwellUntil = 0f;
                Chatter(VoiceTopic.Alert);
            }

            motor.MoveTo(goal, false, false);
            bool gaveUp = Now - goalSetAt > 12f;
            if (!gaveUp && (!motor.HasArrived || Now - goalSetAt < 0.5f))
            {
                return;
            }

            if (dwellUntil <= 0f)
            {
                dwellUntil = Now + 1.5f;
            }

            LookAround();
            if (Now >= dwellUntil || gaveUp)
            {
                heardNoise = false;
                hasGoal = false;
            }
        }

        private void Hunt()
        {
            TriadCharacter prey = self.Runtime.Find(preyId);
            if (prey == null)
            {
                return;
            }

            float distance = Vector3.Distance(self.Position, prey.Position);
            float reach = self.Runtime.Config.combat.attackRange * 0.85f;
            if (preyVisible && distance < 6f)
            {
                motor.FaceTowards(prey.Position);
            }
            else
            {
                motor.FaceMovement();
            }

            // Out of sight, the bot only knows the last place it saw the target.
            Vector3 destination = preyVisible ? prey.Position : preyLastSeen;
            motor.MoveTo(destination, distance > 3f, false);

            if (!preyVisible || distance > reach)
            {
                strikeReadyAt = float.MaxValue;
                return;
            }

            if (strikeReadyAt >= float.MaxValue)
            {
                strikeReadyAt = Now + config.reactionSeconds * Random.Range(0.7f, 1.5f);
            }

            if (Now >= strikeReadyAt)
            {
                self.Runtime.Attack(self, prey.Position - self.Position);
                strikeReadyAt = Now + self.Runtime.Config.combat.attackCooldown + Random.Range(0.05f, 0.35f);
            }
        }

        /// <summary>Wait beside the target's expected path instead of chasing it.</summary>
        private void Ambush()
        {
            if (!hasGoal)
            {
                goal = self.Runtime.Level.HidingPointNear(self.Position, preyLastSeen);
                hasGoal = true;
                goalSetAt = Now;
            }

            if (motor.HasArrived)
            {
                motor.Stop(true);
                motor.FaceTowards(preyLastSeen);
            }
            else
            {
                motor.MoveTo(goal, false, true);
            }

            if (preyVisible && Vector3.Distance(self.Position, preyLastSeen) < 5f)
            {
                Enter(BotState.Hunt);
            }
        }

        private void Escape()
        {
            bool repick = !hasGoal || motor.HasArrived || Now - goalSetAt > 4f;
            if (repick)
            {
                goal = self.Runtime.Level.FleePoint(self.Position, threatLastSeen);
                hasGoal = true;
                goalSetAt = Now;
            }

            motor.MoveTo(goal, true, false);
        }

        // ---------- Abilities, voice, events ----------

        private void UseEscapeAbility()
        {
            if (self.State.Faction == Faction.Hiders)
            {
                self.Runtime.UseAbility(self, AbilityId.Decoy);
            }
            else if (self.State.Faction == Faction.Seekers)
            {
                self.Runtime.UseAbility(self, AbilityId.SprintBoost);
            }
        }

        private void TryUsePatrolAbility()
        {
            if (Random.value > 0.5f)
            {
                return;
            }

            if (self.State.Faction == Faction.Hiders || self.State.Faction == Faction.Seekers)
            {
                self.Runtime.UseAbility(self, AbilitySystem.PrimaryOf(self.State.Faction));
            }
        }

        /// <summary>Seekers and disguised Mimics talk; silence would give Mimics away.</summary>
        private void Chatter(VoiceTopic topic)
        {
            if (Now < nextVoice || self.State.Faction == Faction.Hiders)
            {
                return;
            }

            float interval = personality != null ? personality.voiceInterval : 18f;
            if (interval <= 0f)
            {
                nextVoice = float.MaxValue;
                return;
            }

            nextVoice = Now + interval * Random.Range(0.7f, 1.6f);
            self.Runtime.Voices.Speak(self, topic);
        }

        private void RecordPrey()
        {
            if (self.State.Faction != Faction.Mimics || !preyVisible || Now < nextSample)
            {
                return;
            }

            nextSample = Now + SampleInterval;
            TriadCharacter prey = self.Runtime.Find(preyId);
            if (prey != null)
            {
                observed.Record(new MovementSample(prey.PlanarSpeed, prey.Motor.IsCrouching, prey.transform.eulerAngles.y));
            }
        }

        private void OnNoise(Vector3 position, float radius, int sourceId)
        {
            if (sourceId == self.Id || !self.IsAlive || Vector3.Distance(position, self.Position) > radius)
            {
                return;
            }

            // Teammates are not worth checking on, and nobody walks towards a predator.
            // Judged by appearance, so Seekers still take a Mimic for one of their own.
            TriadCharacter source = self.Runtime.Find(sourceId);
            if (source != null)
            {
                Faction seen = source.State.FactionSeenBy(self.State.Faction);
                if (FactionRelations.RelationTo(self.State.Faction, seen) != FactionRelation.Prey)
                {
                    return;
                }
            }

            heardNoise = true;
            noisePosition = position;
        }

        private void OnTell(TriadCharacter mimic, TellKind kind)
        {
            if (mimic == self)
            {
                if (kind == TellKind.Freeze)
                {
                    motor.Freeze(self.Runtime.Config.disguise.tellSeconds);
                }

                return;
            }

            // Only Seekers are being deceived, so only they have anything to work out.
            bool close = Vector3.Distance(mimic.Position, self.Position) <= config.tellNoticeDistance;
            if (self.IsAlive && self.State.Faction == Faction.Seekers && close && senses.CanSee(mimic))
            {
                senses.Suspicion.Raise(mimic.Id, config.suspicionPerTell);
            }
        }

        /// <summary>Being struck by a "teammate", or seeing it happen, leaves no doubt.</summary>
        private void OnMimicStruck(TriadCharacter mimic, TriadCharacter victim)
        {
            if (self.State.Faction != Faction.Seekers || !self.IsAlive)
            {
                return;
            }

            if (victim == self || senses.CanSee(mimic))
            {
                senses.Suspicion.Raise(mimic.Id, config.suspicionThreshold * 1.5f);
            }
        }
    }
}
