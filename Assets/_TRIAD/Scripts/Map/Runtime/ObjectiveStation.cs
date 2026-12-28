using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>A data terminal. Each team can download from it once.</summary>
    public sealed class ObjectiveStation : Interactable
    {
        private static readonly Color Offline = new Color(0.05f, 0.06f, 0.07f);
        private static readonly Color Online = new Color(0.2f, 0.75f, 0.9f);

        private MatchRuntime runtime;
        private Renderer screen;
        private Material onlineScreen;
        private Light glow;
        private bool lit;

        public int StationId { get; private set; }
        public Vector3 StandPoint { get; private set; }
        public string AreaName { get; private set; }

        public override float HoldSeconds
        {
            get { return runtime != null ? runtime.Config.pacing.objectiveHoldSeconds : 3f; }
        }

        public void Configure(int stationId, Vector3 standPoint, string areaName)
        {
            StationId = stationId;
            StandPoint = standPoint;
            AreaName = areaName;
            Material shell = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.3f, 0.33f, 0.36f), 0.45f, 0.3f);
            Material dark = MaterialLibrary.Surface(new Color(0.06f, 0.065f, 0.07f), 0.4f);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Console", transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 1f, 0.5f), shell, true);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Bezel", transform, new Vector3(0f, 1.32f, -0.08f), new Vector3(1f, 0.66f, 0.1f), dark, false);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Keyboard", transform, new Vector3(0f, 1.02f, 0.12f), new Vector3(0.6f, 0.03f, 0.2f), dark, false);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Trim", transform, new Vector3(0f, 0.12f, 0.255f), new Vector3(1.1f, 0.06f, 0.02f), MaterialLibrary.Glow(Online * 0.4f), false);
            onlineScreen = MaterialLibrary.Screen(SignFactory.Terminal("DATA " + stationId.ToString("00"), Online, stationId * 7), 1.5f);

            // A quad shows its front towards local -Z, so it is turned to face the room.
            GameObject panel = PrimitiveFactory.Create(PrimitiveType.Quad, "Screen", transform, new Vector3(0f, 1.32f, -0.024f), new Vector3(0.9f, 0.56f, 1f), MaterialLibrary.Surface(Offline), true);
            panel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            screen = panel.GetComponent<Renderer>();

            GameObject lightObject = new GameObject("Glow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.4f, 0.6f);
            glow = lightObject.AddComponent<Light>();
            glow.color = Online;
            glow.range = 3.5f;
            glow.intensity = 1.2f;
            glow.enabled = false;
        }

        public void Attach(MatchRuntime match)
        {
            runtime = match;
        }

        public bool IsOpenTo(TriadCharacter user)
        {
            return runtime.Simulation.Objectives.IsAvailableTo(StationId, user.State.Faction);
        }

        public override string PromptFor(TriadCharacter user)
        {
            return IsOpenTo(user) ? "HOLD E  DOWNLOAD DATA" : "NO DATA FOR YOUR TEAM";
        }

        public override bool CanUse(TriadCharacter user)
        {
            return IsOpenTo(user);
        }

        public override void Use(TriadCharacter user)
        {
            runtime.CompleteObjective(user, StationId);
        }

        private void Update()
        {
            if (runtime == null || runtime.LocalCharacter == null)
            {
                return;
            }

            // Lit for what the local player's team can still collect.
            bool available = IsOpenTo(runtime.LocalCharacter);
            if (available == lit)
            {
                return;
            }

            lit = available;
            glow.enabled = available;
            screen.sharedMaterial = available ? onlineScreen : MaterialLibrary.Surface(Offline);
        }
    }
}
