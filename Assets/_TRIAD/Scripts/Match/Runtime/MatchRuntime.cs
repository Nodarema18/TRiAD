using System;
using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Hosts the authoritative simulation and connects it to the world. All requests
    /// (attack, ability, objective) come through here, which makes this class the line
    /// between client and server when networking is added.
    /// </summary>
    public sealed class MatchRuntime : MonoBehaviour
    {
        private static readonly string[] Callsigns =
        {
            "VANCE", "OKORO", "LINDQVIST", "REYES", "HALE", "TANAKA",
            "MOREAU", "SINGH", "KOWAL", "DRUMMOND", "ASHBY", "NAKO"
        };

        private readonly List<TriadCharacter> characters = new List<TriadCharacter>();
        private readonly Dictionary<int, TriadCharacter> byId = new Dictionary<int, TriadCharacter>();
        private readonly Dictionary<int, Vector3> fixedSpawns = new Dictionary<int, Vector3>();
        private AbilityEffects abilityEffects;
        private PacingDirector pacing;
        private float nextEncounterCheck;

        public event Action<Vector3, float, int> NoiseMade;
        public event Action<string> Announced;
        public event Action<AttackResult> LocalAttackResolved;
        public event Action<TriadCharacter, TellKind> TellShown;
        public event Action<Combatant, Combatant> CharacterEliminated;

        /// <summary>A Mimic struck a Seeker, in front of whoever could see it.</summary>
        public event Action<TriadCharacter, TriadCharacter> MimicStruck;

        public MatchSimulation Simulation { get; private set; }
        public GameConfig Config { get; private set; }
        public LevelBuilder Level { get; private set; }
        public SoundBank Sounds { get; private set; }
        public VoiceDirector Voices { get; private set; }
        public TriadCharacter LocalCharacter { get; private set; }

        public IReadOnlyList<TriadCharacter> Characters
        {
            get { return characters; }
        }

        public void Begin(GameConfig config, int seed, LevelBuilder level, SoundBank sounds, Faction preferred)
        {
            Prepare(config, seed, level, sounds);
            SpawnEveryone(preferred);
            Level.AttachMatch(this);
            gameObject.AddComponent<SuspenseDirector>().Configure(this);
            Simulation.Match.Begin();
        }

        /// <summary>
        /// Sets everything up without characters, for the developer scenario. Add bots with
        /// SpawnBotAt, then start the clock with Simulation.Match.Begin.
        /// </summary>
        public void Prepare(GameConfig config, int seed, LevelBuilder level, SoundBank sounds)
        {
            Config = config;
            Level = level;
            Sounds = sounds;
            Simulation = new MatchSimulation(config, seed);
            Voices = new VoiceDirector(this);
            abilityEffects = new AbilityEffects(this);
            pacing = new PacingDirector(this);

            Simulation.Match.StateChanged += OnStateChanged;
            Simulation.Combat.Damaged += OnDamaged;
            Simulation.Combat.Eliminated += OnEliminated;
            Simulation.Respawned += OnRespawned;
            Simulation.Left += OnLeft;
            Simulation.Disguises.DisguiseChanged += OnDisguiseChanged;
            Simulation.Disguises.TellShown += OnTell;
            gameObject.AddComponent<PerceptionDirector>().Configure(this);
        }

        /// <summary>Places a bot that always returns to the same spot. Developer scenario only.</summary>
        public TriadCharacter SpawnBotAt(string callsign, Faction faction, Vector3 position, float yaw, MimicPersonalityProfile personality)
        {
            Combatant state = Simulation.Join(characters.Count + 1, callsign, faction, true);
            TriadCharacter character = CreateBot(state, position, personality);
            character.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            characters.Add(character);
            byId.Add(state.Id, character);
            fixedSpawns[state.Id] = position;
            return character;
        }

        public TriadCharacter Find(int id)
        {
            return byId.TryGetValue(id, out TriadCharacter found) ? found : null;
        }

        public void Attack(TriadCharacter attacker, Vector3 aim)
        {
            TriadCharacter target = HitDetection.FindTarget(attacker, aim, characters, Config.combat);
            int targetId = target != null ? target.Id : CombatSystem.NoTarget;
            float distance = target != null ? Vector3.Distance(attacker.Position, target.Position) : 0f;
            bool behind = target != null && HitDetection.IsBehind(attacker, target);

            AttackResult result = Simulation.TryAttack(attacker.Id, targetId, distance, behind);
            bool swung = result.Outcome != AttackOutcome.OnCooldown
                && result.Outcome != AttackOutcome.CombatDisabled
                && result.Outcome != AttackOutcome.AttackerUnavailable;
            if (swung)
            {
                attacker.Perception.PlaySwing();
                attacker.PlaySound(Sounds.Swing, 0.6f, 1f);
                MakeNoise(attacker.Position, 9f, attacker.Id);
            }

            if (attacker.IsLocal && LocalAttackResolved != null)
            {
                LocalAttackResolved(result);
            }
        }

        public bool UseAbility(TriadCharacter user, AbilityId ability)
        {
            return abilityEffects.TryUse(user, ability);
        }

        public bool CompleteObjective(TriadCharacter user, int stationId)
        {
            return Simulation.TryCompleteObjective(user.Id, stationId);
        }

        /// <param name="sourceId">The character who made it, or -1 for the environment.</param>
        public void MakeNoise(Vector3 position, float radius, int sourceId)
        {
            if (NoiseMade != null)
            {
                NoiseMade(position, radius, sourceId);
            }
        }

        public void Announce(string message)
        {
            if (Announced != null)
            {
                Announced(message);
            }
        }

        private void Update()
        {
            if (Simulation == null)
            {
                return;
            }

            Simulation.Tick(Time.deltaTime);
            if (!Simulation.Match.CombatEnabled)
            {
                return;
            }

            pacing.Tick();
            if (Simulation.Now >= nextEncounterCheck)
            {
                nextEncounterCheck = Simulation.Now + 0.25f;
                ObserveEncounters();
            }
        }

        private void ObserveEncounters()
        {
            foreach (TriadCharacter prey in characters)
            {
                Faction predatorFaction = FactionRelations.PredatorOf(prey.State.Faction);
                foreach (TriadCharacter predator in characters)
                {
                    if (predator.State.Faction != predatorFaction)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(prey.Position, predator.Position);
                    bool inRange = distance <= Config.scoring.encounterDistance;
                    bool inSight = inRange && HitDetection.HasLineOfSight(predator.EyePosition, prey.ChestPosition);
                    Simulation.ObservePair(prey.Id, predator.Id, distance, inSight);
                }
            }
        }

        private void SpawnEveryone(Faction preferred)
        {
            int total = Config.match.playersPerTeam * FactionRelations.PlayableCount;
            Faction[] wishes = new Faction[total];
            wishes[0] = preferred;
            Faction[] teams = TeamAssigner.Assign(wishes, Config.match.playersPerTeam, Simulation.Random);
            int mimicIndex = Simulation.Random.Next(1000);

            for (int i = 0; i < total; i++)
            {
                string callsign = i < Callsigns.Length ? Callsigns[i] : "UNIT-" + (i + 1);
                bool isHuman = i == 0;
                Combatant state = Simulation.Join(i + 1, callsign, teams[i], !isHuman);
                Vector3 position = Level.PickSpawn(teams[i], characters, Simulation.Random);
                TriadCharacter character = isHuman
                    ? CreateHuman(state, position)
                    : CreateBot(state, position, PersonalityFor(teams[i], mimicIndex));

                characters.Add(character);
                byId.Add(state.Id, character);
                if (!isHuman && teams[i] == Faction.Mimics)
                {
                    mimicIndex++;
                }
            }
        }

        private TriadCharacter CreateHuman(Combatant state, Vector3 position)
        {
            GameObject instance = new GameObject("Player - " + state.Name);
            instance.transform.SetParent(transform, false);
            instance.transform.position = position;
            instance.AddComponent<CharacterController>();
            FirstPersonController controller = instance.AddComponent<FirstPersonController>();
            TriadCharacter character = instance.AddComponent<TriadCharacter>();
            controller.Configure(Config.movement, character);
            controller.ViewCamera.GetComponent<PerceptionView>().Observer = state.Faction;
            character.Initialize(this, state, controller, true);
            instance.AddComponent<PlayerActions>().Configure(character, controller);
            LocalCharacter = character;
            return character;
        }

        private MimicPersonalityProfile PersonalityFor(Faction faction, int mimicIndex)
        {
            MimicPersonalityProfile[] options = Config.ai.personalities;
            return faction == Faction.Mimics && options.Length > 0 ? options[mimicIndex % options.Length] : null;
        }

        private TriadCharacter CreateBot(Combatant state, Vector3 position, MimicPersonalityProfile personality)
        {
            GameObject instance = new GameObject("Bot - " + state.Name + " (" + state.Faction + ")");
            instance.transform.SetParent(transform, false);
            instance.transform.position = position;
            BotMotor motor = instance.AddComponent<BotMotor>();
            TriadCharacter character = instance.AddComponent<TriadCharacter>();
            motor.Configure(Config.movement, character);
            character.Initialize(this, state, motor, false);

            instance.AddComponent<BotBrain>().Configure(character, motor, personality);
            return character;
        }

        private void OnStateChanged(MatchState state)
        {
            switch (state)
            {
                case MatchState.Preparation:
                    Announce("PREPARATION - DOORS ARE SEALED");
                    break;
                case MatchState.ActiveMatch:
                    Level.SetDoorsLocked(fixedSpawns.Count > 0);
                    Level.RevealObjectives(Simulation.Objectives, 0, Config.pacing.baseObjectives);
                    Announce("THE HUNT BEGINS");
                    break;
                case MatchState.FinalMinute:
                    Level.RevealObjectives(Simulation.Objectives, Config.pacing.baseObjectives, Config.pacing.finalMinuteObjectives);
                    Level.BeginEmergency();
                    Announce("FINAL MINUTE - NEW DATA STATIONS ONLINE");
                    break;
                case MatchState.MatchFinished:
                    Announce("TIME");
                    break;
            }
        }

        private void OnDamaged(Combatant attacker, Combatant victim, float amount)
        {
            TriadCharacter body = Find(victim.Id);
            if (body != null)
            {
                body.PlaySound(Sounds.Hit, 0.9f, 1f);
                MakeNoise(body.Position, 16f, victim.Id);
            }

            TriadCharacter striker = Find(attacker.Id);
            if (body != null && striker != null && attacker.Faction == Faction.Mimics && MimicStruck != null)
            {
                MimicStruck(striker, body);
            }
        }

        private void OnEliminated(Combatant attacker, Combatant victim, List<Combatant> helpers)
        {
            TriadCharacter body = Find(victim.Id);
            if (body != null)
            {
                body.OnEliminated();
            }

            if (CharacterEliminated != null)
            {
                CharacterEliminated(attacker, victim);
            }
        }

        private void OnRespawned(Combatant combatant)
        {
            TriadCharacter body = Find(combatant.Id);
            if (body != null)
            {
                if (!fixedSpawns.TryGetValue(combatant.Id, out Vector3 position))
                {
                    position = Level.PickSpawn(combatant.Faction, characters, Simulation.Random);
                }

                body.OnRespawned(position, UnityEngine.Random.Range(0f, 360f));
                pacing.Forget(combatant.Id);
            }
        }

        private void OnLeft(Combatant combatant)
        {
            TriadCharacter body = Find(combatant.Id);
            if (body == null)
            {
                return;
            }

            characters.Remove(body);
            byId.Remove(combatant.Id);
            pacing.Forget(combatant.Id);
            Destroy(body.gameObject);
        }

        private void OnDisguiseChanged(Combatant mimic)
        {
            TriadCharacter body = Find(mimic.Id);
            if (body != null)
            {
                body.Perception.RefreshIdentity();
            }
        }

        private void OnTell(Combatant mimic, TellKind kind)
        {
            TriadCharacter body = Find(mimic.Id);
            if (body == null)
            {
                return;
            }

            if (kind == TellKind.WrongVoiceLine)
            {
                Voices.SpeakWrongLine(body);
            }
            else
            {
                body.Perception.PlayTell(kind, Config.disguise.tellSeconds);
            }

            if (TellShown != null)
            {
                TellShown(body, kind);
            }
        }
    }
}
