using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    public enum MovementState
    {
        Idle = 0,
        Walking = 1,
        Sprinting = 2,
        Crouching = 3,
        Airborne = 4
    }

    /// <summary>Human movement and camera: walk, sprint, crouch, jump, mouse look.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour, ICharacterMotor
    {
        private const float CoyoteSeconds = 0.12f;
        private const float JumpBufferSeconds = 0.12f;

        private MovementConfig config;
        private CharacterController controller;
        private TriadCharacter character;
        private Transform cameraPivot;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float pitch;
        private float sinceGrounded;
        private float sinceJumpPressed = 1f;
        private float bobPhase;
        private bool motorEnabled = true;

        public Camera ViewCamera { get; private set; }
        public StaminaPool Stamina { get; private set; }
        public MovementState MoveState { get; private set; }

        /// <summary>False while a menu is open.</summary>
        public bool InputEnabled { get; set; }

        public Vector3 Velocity
        {
            get { return motorEnabled ? new Vector3(planarVelocity.x, verticalVelocity, planarVelocity.z) : Vector3.zero; }
        }

        public bool IsCrouching { get; private set; }

        public bool IsSprinting
        {
            get { return MoveState == MovementState.Sprinting; }
        }

        public void Configure(MovementConfig movement, TriadCharacter owner)
        {
            config = movement;
            character = owner;
            Stamina = new StaminaPool(movement);
            InputEnabled = true;

            controller = GetComponent<CharacterController>();
            controller.radius = 0.35f;
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.03f;
            ApplyHeight(config.standingHeight);

            cameraPivot = new GameObject("Player Camera").transform;
            cameraPivot.SetParent(transform, false);
            cameraPivot.localPosition = new Vector3(0f, config.standingHeight - 0.18f, 0f);
            ViewCamera = cameraPivot.gameObject.AddComponent<Camera>();
            cameraPivot.gameObject.AddComponent<AudioListener>();
            CameraSetup.Apply(ViewCamera, Faction.None);
        }

        public void Teleport(Vector3 position, float yaw)
        {
            // CharacterController ignores direct position changes while enabled.
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = motorEnabled;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            pitch = 0f;
            Stamina.Refill();
        }

        public void SetMotorEnabled(bool value)
        {
            motorEnabled = value;
            controller.enabled = value;
            MoveState = MovementState.Idle;
        }

        private void Update()
        {
            if (config == null || !motorEnabled || Time.deltaTime <= 0f)
            {
                return;
            }

            Vector2 move = InputEnabled ? PlayerInputReader.Move : Vector2.zero;
            if (InputEnabled)
            {
                Look();
            }

            UpdateCrouch();
            UpdateMovement(move);
            UpdateCamera();
        }

        private void Look()
        {
            Vector2 look = PlayerInputReader.Look * SessionOptions.MouseSensitivity;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        }

        private void UpdateCrouch()
        {
            bool wants = InputEnabled && PlayerInputReader.CrouchHeld;
            if (wants)
            {
                IsCrouching = true;
            }
            else if (IsCrouching && HasHeadroom())
            {
                IsCrouching = false;
            }

            float target = IsCrouching ? config.crouchingHeight : config.standingHeight;
            ApplyHeight(Mathf.MoveTowards(controller.height, target, 5f * Time.deltaTime));
        }

        private bool HasHeadroom()
        {
            float radius = controller.radius * 0.9f;
            Vector3 bottom = transform.position + Vector3.up * (radius + 0.1f);
            Vector3 top = transform.position + Vector3.up * (config.standingHeight - radius);
            return !Physics.CheckCapsule(bottom, top, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void UpdateMovement(Vector2 move)
        {
            bool grounded = controller.isGrounded;
            sinceGrounded = grounded ? 0f : sinceGrounded + Time.deltaTime;
            sinceJumpPressed = InputEnabled && PlayerInputReader.JumpPressed ? 0f : sinceJumpPressed + Time.deltaTime;

            bool moving = move.sqrMagnitude > 0.01f;
            bool sprinting = moving && move.y > 0.1f && !IsCrouching && PlayerInputReader.SprintHeld && Stamina.CanSprint;
            Stamina.Tick(Time.deltaTime, sprinting);

            float speed = IsCrouching ? config.crouchSpeed : sprinting ? config.sprintSpeed : config.walkSpeed;
            speed *= character.SpeedMultiplier;
            Vector3 wanted = (transform.right * move.x + transform.forward * move.y) * speed;
            float control = grounded ? 1f : config.airControl;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wanted, config.acceleration * control * Time.deltaTime);

            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -3f;
            }

            if (sinceJumpPressed < JumpBufferSeconds && sinceGrounded < CoyoteSeconds && !IsCrouching)
            {
                verticalVelocity = Mathf.Sqrt(-2f * config.gravity * config.jumpHeight);
                sinceJumpPressed = 1f;
                sinceGrounded = 1f;
            }

            verticalVelocity += config.gravity * Time.deltaTime;
            Vector3 motion = planarVelocity + Vector3.up * verticalVelocity;
            CollisionFlags flags = controller.Move(motion * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            MoveState = Classify(grounded, moving, sprinting);
        }

        private MovementState Classify(bool grounded, bool moving, bool sprinting)
        {
            if (!grounded && sinceGrounded > CoyoteSeconds)
            {
                return MovementState.Airborne;
            }

            if (IsCrouching)
            {
                return MovementState.Crouching;
            }

            if (!moving)
            {
                return MovementState.Idle;
            }

            return sprinting ? MovementState.Sprinting : MovementState.Walking;
        }

        private void UpdateCamera()
        {
            float speed = planarVelocity.magnitude;
            bobPhase += speed * Time.deltaTime * 1.9f;
            float bob = controller.isGrounded ? Mathf.Sin(bobPhase) * 0.025f * Mathf.Clamp01(speed / config.walkSpeed) : 0f;
            cameraPivot.localPosition = new Vector3(0f, controller.height - 0.18f + bob, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
