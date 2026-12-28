using Triad.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Triad.Game
{
    /// <summary>Moves a bot over the NavMesh under the same speed and stamina rules as people.</summary>
    public sealed class BotMotor : MonoBehaviour, ICharacterMotor
    {
        private MovementConfig config;
        private TriadCharacter character;
        private NavMeshAgent agent;
        private bool wantsCrouch;
        private bool wantsSprint;
        private bool hasFacing;
        private Vector3 facing;
        private float speedLimit = float.MaxValue;
        private float frozenFor;

        public StaminaPool Stamina { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }

        public Vector3 Velocity
        {
            get { return agent != null && agent.enabled ? agent.velocity : Vector3.zero; }
        }

        public bool HasArrived
        {
            get { return !IsReady || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f); }
        }

        private bool IsReady
        {
            get { return agent != null && agent.enabled && agent.isOnNavMesh; }
        }

        public void Configure(MovementConfig movement, TriadCharacter owner)
        {
            config = movement;
            character = owner;
            Stamina = new StaminaPool(movement);
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.acceleration = 30f;
            agent.angularSpeed = 0f;
            agent.updateRotation = false;
            agent.stoppingDistance = 0.2f;
            agent.autoBraking = true;
        }

        public void MoveTo(Vector3 destination, bool sprint, bool crouch)
        {
            wantsSprint = sprint;
            wantsCrouch = crouch;
            if (!IsReady)
            {
                return;
            }

            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                if ((agent.destination - hit.position).sqrMagnitude > 0.2f || !agent.hasPath)
                {
                    agent.SetDestination(hit.position);
                }
            }
        }

        public void Stop(bool crouch)
        {
            wantsSprint = false;
            wantsCrouch = crouch;
            if (IsReady)
            {
                agent.isStopped = true;
            }
        }

        /// <summary>Caps speed, so a Mimic can match the pace of whoever it follows.</summary>
        public void LimitSpeed(float metresPerSecond)
        {
            speedLimit = metresPerSecond;
        }

        public void FaceTowards(Vector3 point)
        {
            hasFacing = true;
            facing = point - transform.position;
        }

        public void FaceMovement()
        {
            hasFacing = false;
        }

        public void Freeze(float seconds)
        {
            frozenFor = seconds;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            agent.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            agent.enabled = true;
            Stamina.Refill();
        }

        public void SetMotorEnabled(bool value)
        {
            agent.enabled = value;
            IsSprinting = false;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            IsCrouching = wantsCrouch || LevelBuilder.IsVentAt(transform.position);
            bool moving = agent.velocity.sqrMagnitude > 0.2f;
            IsSprinting = wantsSprint && moving && !IsCrouching && Stamina.CanSprint;
            Stamina.Tick(Time.deltaTime, IsSprinting);

            float speed = IsCrouching ? config.crouchSpeed : wantsSprint && Stamina.CanSprint ? config.sprintSpeed : config.walkSpeed;
            speed = Mathf.Min(speed * character.SpeedMultiplier, speedLimit);
            if (frozenFor > 0f)
            {
                frozenFor -= Time.deltaTime;
                speed = 0f;
                agent.velocity = Vector3.zero;
            }

            agent.speed = speed;
            Turn();
        }

        private void Turn()
        {
            Vector3 direction = hasFacing ? facing : agent.velocity;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.05f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 420f * Time.deltaTime);
        }
    }
}
