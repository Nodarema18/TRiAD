using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Links one Combatant in the rules to a body in the world. Used by the human
    /// player and by every bot.
    /// </summary>
    public sealed class TriadCharacter : MonoBehaviour
    {
        /// <summary>Unity's built-in "Ignore Raycast" layer, so bodies never block line of sight.</summary>
        public const int BodyLayer = 2;

        private AudioSource voice;
        private float strideDistance;
        private float boostUntil;
        private float revealedUntil;
        private Faction revealedTo;

        public Combatant State { get; private set; }
        public MatchRuntime Runtime { get; private set; }
        public ICharacterMotor Motor { get; private set; }
        /// <summary>What each observer sees of this character.</summary>
        public FactionPerceptionController Perception { get; private set; }
        public bool IsLocal { get; private set; }

        public int Id
        {
            get { return State.Id; }
        }

        public bool IsAlive
        {
            get { return State.IsAlive; }
        }

        public Vector3 Position
        {
            get { return transform.position; }
        }

        public Vector3 EyePosition
        {
            get { return transform.position + Vector3.up * (Motor.IsCrouching ? 0.95f : 1.62f); }
        }

        public Vector3 ChestPosition
        {
            get { return transform.position + Vector3.up * (Motor.IsCrouching ? 0.6f : 1.1f); }
        }

        public float PlanarSpeed
        {
            get
            {
                Vector3 velocity = Motor.Velocity;
                velocity.y = 0f;
                return velocity.magnitude;
            }
        }

        public float SpeedMultiplier
        {
            get { return Runtime.Simulation.Now < boostUntil ? Runtime.Config.abilities.sprintBoostMultiplier : 1f; }
        }

        public void Initialize(MatchRuntime runtime, Combatant state, ICharacterMotor motor, bool isLocal)
        {
            Runtime = runtime;
            State = state;
            Motor = motor;
            IsLocal = isLocal;
            gameObject.layer = BodyLayer;

            Perception = gameObject.AddComponent<FactionPerceptionController>();
            Perception.Configure(state);
            Perception.SetVisible(!isLocal);

            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = isLocal ? 0f : 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 1f;
            voice.maxDistance = 20f;
            voice.playOnAwake = false;
        }

        public void OnEliminated()
        {
            Motor.SetMotorEnabled(false);
            Perception.SetVisible(false);
        }

        public void OnRespawned(Vector3 position, float yaw)
        {
            Perception.SetVisible(!IsLocal);
            Motor.Teleport(position, yaw);
            Motor.SetMotorEnabled(true);
        }

        public void Boost(float seconds)
        {
            boostUntil = Runtime.Simulation.Now + seconds;
        }

        public void Reveal(Faction viewers, float seconds)
        {
            revealedTo = viewers;
            revealedUntil = Runtime.Simulation.Now + seconds;
        }

        public bool IsRevealedTo(Faction viewer)
        {
            return viewer == revealedTo && Runtime.Simulation.Now < revealedUntil;
        }

        public void PlaySound(AudioClip clip, float volume, float pitch)
        {
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        private void Update()
        {
            if (State == null || !State.IsAlive)
            {
                return;
            }

            float instability = State.Disguise.Instability(Runtime.Simulation.Now, Runtime.Config.disguise);
            Perception.Animate(PlanarSpeed, Motor.IsCrouching, instability, Time.deltaTime);
            TickFootsteps();
        }

        private void TickFootsteps()
        {
            float speed = PlanarSpeed;
            if (speed < 0.4f || Mathf.Abs(Motor.Velocity.y) > 4f)
            {
                return;
            }

            strideDistance += speed * Time.deltaTime;
            float strideLength = Motor.IsSprinting ? 2.4f : 1.7f;
            if (strideDistance < strideLength)
            {
                return;
            }

            strideDistance = 0f;
            MovementConfig movement = Runtime.Config.movement;
            float radius = movement.walkNoiseRadius;
            float volume = 0.35f;
            if (Motor.IsCrouching)
            {
                radius = movement.crouchNoiseRadius;
                volume = 0.08f;
            }
            else if (Motor.IsSprinting)
            {
                radius = movement.sprintNoiseRadius;
                volume = 0.65f;
            }

            PlaySound(Runtime.Sounds.Footstep, volume, Random.Range(0.9f, 1.1f));
            Runtime.MakeNoise(Position, radius, Id);
        }
    }
}
