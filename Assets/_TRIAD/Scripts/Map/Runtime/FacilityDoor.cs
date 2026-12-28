using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// A sliding door. People press E, bots trigger it by walking up. It blocks sight
    /// while closed and makes noise whenever it moves.
    /// </summary>
    public sealed class FacilityDoor : Interactable
    {
        private const float OpenHeight = 2.3f;
        private const float AutoCloseSeconds = 4f;
        private const float BotReach = 2.2f;

        private MatchRuntime runtime;
        private AudioSource source;
        private SoundBank sounds;
        private Vector3 closedPosition;
        private bool open;
        private float openAmount;
        private float closeIn;
        private Renderer statusLamp;
        private bool locked = true;

        /// <summary>Shown by the lamp on the door: red when sealed, pale blue when usable.</summary>
        public bool Locked
        {
            get { return locked; }
            set
            {
                locked = value;
                Color lamp = value ? FacilityPalette.EmergencyRed : new Color(0.4f, 0.8f, 1f);
                statusLamp.sharedMaterial = MaterialLibrary.Glow(lamp);
            }
        }

        public override float HoldSeconds
        {
            get { return 0f; }
        }

        public void Configure(SoundBank bank, Vector3 size, bool reinforced)
        {
            gameObject.AddComponent<BoxCollider>().size = size;
            BuildPanel(size, reinforced);
            sounds = bank;
            closedPosition = transform.position;
            Locked = true;
            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 22f;
        }

        public void Attach(MatchRuntime match)
        {
            runtime = match;
        }

        public override string PromptFor(TriadCharacter user)
        {
            if (Locked)
            {
                return "SEALED";
            }

            return open ? "E  CLOSE" : "E  OPEN";
        }

        public override bool CanUse(TriadCharacter user)
        {
            return !Locked;
        }

        public override void Use(TriadCharacter user)
        {
            SetOpen(!open, user.Id);
        }

        private void BuildPanel(Vector3 size, bool reinforced)
        {
            Color tint = reinforced ? new Color(0.24f, 0.28f, 0.36f) : new Color(0.4f, 0.42f, 0.43f);
            Material skin = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, tint, 0.45f, 0.3f);
            Material dark = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.14f, 0.15f, 0.16f), 0.4f, 0.3f);
            Material hazard = MaterialLibrary.Textured(SurfaceKind.Hazard, Color.white, 0.35f, 0f);
            GeometryBatch panel = new GeometryBatch();
            panel.Box(Vector3.zero, new Vector3(size.x, size.y, size.z * 0.6f), skin);
            for (int face = -1; face <= 1; face += 2)
            {
                float z = face * size.z * 0.36f;
                panel.Box(new Vector3(0f, -size.y * 0.5f + 0.12f, z), new Vector3(size.x, 0.2f, 0.03f), hazard);
                panel.Box(new Vector3(0f, 0.1f, z), new Vector3(0.06f, size.y * 0.8f, 0.03f), dark);
                panel.Box(new Vector3(-0.45f, 0.5f, z), new Vector3(0.5f, 0.3f, 0.02f), dark);
                panel.Box(new Vector3(0.45f, 0.5f, z), new Vector3(0.5f, 0.3f, 0.02f), dark);
                panel.Box(new Vector3(0.14f, -0.12f, z), new Vector3(0.05f, 0.32f, 0.06f), dark);
                if (reinforced)
                {
                    for (int bar = 0; bar < 3; bar++)
                    {
                        panel.Box(new Vector3(0f, -0.75f + bar * 0.62f, z), new Vector3(size.x, 0.1f, 0.05f), dark);
                    }
                }
            }

            panel.Flush(transform);
            statusLamp = PrimitiveFactory.Create(PrimitiveType.Cube, "Status Lamp", transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.3f, 0.06f, size.z * 0.9f),
                MaterialLibrary.Glow(FacilityPalette.EmergencyRed), false).GetComponent<Renderer>();
        }

        private void SetOpen(bool value, int userId)
        {
            open = value;
            closeIn = AutoCloseSeconds;
            source.PlayOneShot(sounds.Door, 0.7f);
            if (runtime != null)
            {
                runtime.MakeNoise(closedPosition, 11f, userId);
            }
        }

        private void Update()
        {
            if (runtime == null)
            {
                return;
            }

            bool someoneInside = false;
            foreach (TriadCharacter character in runtime.Characters)
            {
                if (!character.IsAlive)
                {
                    continue;
                }

                Vector3 offset = character.Position - closedPosition;
                bool sameFloor = Mathf.Abs(offset.y) < 2.5f;
                offset.y = 0f;
                float distance = offset.magnitude;
                someoneInside |= sameFloor && distance < 1.6f;
                if (!open && !Locked && !character.IsLocal && sameFloor && distance < BotReach && character.PlanarSpeed > 0.3f)
                {
                    SetOpen(true, character.Id);
                }
            }

            if (open)
            {
                closeIn = someoneInside ? AutoCloseSeconds : closeIn - Time.deltaTime;
                if (closeIn <= 0f)
                {
                    SetOpen(false, -1);
                }
            }

            openAmount = Mathf.MoveTowards(openAmount, open ? 1f : 0f, Time.deltaTime * 4f);
            transform.position = closedPosition + Vector3.up * (OpenHeight * openAmount);
        }
    }
}
