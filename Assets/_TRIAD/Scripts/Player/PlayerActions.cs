using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Turns the human player's key presses into requests to the match.</summary>
    public sealed class PlayerActions : MonoBehaviour
    {
        private const float InteractRange = 2.6f;

        private TriadCharacter character;
        private FirstPersonController controller;
        private Light flashlight;
        private Transform baton;
        private float swingTime;
        private float holdTime;
        private Interactable holding;

        /// <summary>What the crosshair is on, or null.</summary>
        public Interactable Focus { get; private set; }

        public float HoldFraction
        {
            get { return holding != null ? Mathf.Clamp01(holdTime / Mathf.Max(0.01f, holding.HoldSeconds)) : 0f; }
        }

        public void Configure(TriadCharacter owner, FirstPersonController firstPerson)
        {
            character = owner;
            controller = firstPerson;
            Transform view = firstPerson.ViewCamera.transform;

            GameObject lightObject = new GameObject("Flashlight");
            lightObject.transform.SetParent(view, false);
            lightObject.transform.localPosition = new Vector3(0.2f, -0.2f, 0.1f);
            flashlight = lightObject.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.range = 22f;
            flashlight.spotAngle = 55f;
            flashlight.intensity = 2.2f;
            flashlight.color = new Color(1f, 0.95f, 0.85f);
            flashlight.shadows = LightShadows.Soft;

            baton = HandTool.Build(view, owner.State.Faction);
        }

        private void Update()
        {
            if (character == null)
            {
                return;
            }

            AnimateBaton();
            if (!character.IsAlive || !controller.InputEnabled || Time.timeScale <= 0f)
            {
                Focus = null;
                CancelHold();
                return;
            }

            if (PlayerInputReader.AttackPressed)
            {
                swingTime = 0.28f;
                character.Runtime.Attack(character, controller.ViewCamera.transform.forward);
            }

            if (PlayerInputReader.PrimaryPressed)
            {
                character.Runtime.UseAbility(character, AbilitySystem.PrimaryOf(character.State.Faction));
            }

            if (PlayerInputReader.SecondaryPressed)
            {
                character.Runtime.UseAbility(character, AbilitySystem.SecondaryOf(character.State.Faction));
            }

            if (PlayerInputReader.FlashlightPressed)
            {
                flashlight.enabled = !flashlight.enabled;
            }

            UpdateInteraction();
        }

        private void UpdateInteraction()
        {
            Focus = FindFocus();
            if (Focus == null || !Focus.CanUse(character))
            {
                CancelHold();
                return;
            }

            if (Focus.HoldSeconds <= 0f)
            {
                CancelHold();
                if (PlayerInputReader.InteractPressed)
                {
                    Focus.Use(character);
                }

                return;
            }

            if (!PlayerInputReader.InteractHeld)
            {
                CancelHold();
                return;
            }

            if (holding != Focus)
            {
                holding = Focus;
                holdTime = 0f;
            }

            holdTime += Time.deltaTime;
            if (holdTime >= Focus.HoldSeconds)
            {
                Focus.Use(character);
                CancelHold();
            }
        }

        private Interactable FindFocus()
        {
            Transform view = controller.ViewCamera.transform;
            if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, InteractRange))
            {
                return null;
            }

            return hit.collider.GetComponentInParent<Interactable>();
        }

        private void CancelHold()
        {
            holding = null;
            holdTime = 0f;
        }

        private void AnimateBaton()
        {
            swingTime = Mathf.Max(0f, swingTime - Time.deltaTime);
            float arc = Mathf.Sin(swingTime / 0.28f * Mathf.PI);
            float sway = Mathf.Sin(Time.time * 1.4f) * 0.006f;
            float stride = Mathf.Clamp01(character.PlanarSpeed / 4f) * 0.012f;
            baton.localPosition = new Vector3(0.3f + Mathf.Sin(Time.time * 7f) * stride - arc * 0.12f, -0.3f + sway + Mathf.Abs(Mathf.Cos(Time.time * 7f)) * stride, 0.42f + arc * 0.16f);
            baton.localRotation = Quaternion.Euler(-12f + arc * 58f, -8f - arc * 48f, 0f);
            baton.gameObject.SetActive(character.IsAlive);
        }
    }
}
