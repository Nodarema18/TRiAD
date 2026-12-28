using System.Text;
using Triad.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>
    /// "The Impostor Encounter": one Hider, one Seeker and one Mimic in the Research
    /// Laboratory, drawn for three observers at once. It checks the Dual Reality rules live
    /// on the real characters. It simulates observers on one machine; it does not test
    /// networking.
    /// </summary>
    public sealed class ImpostorEncounter : MonoBehaviour
    {
        private static readonly Faction[] Observers = { Faction.Hiders, Faction.Seekers, Faction.Mimics };

        private readonly Camera[] cameras = new Camera[3];
        private readonly Text[] captions = new Text[3];
        private TriadBootstrap game;
        private MatchRuntime runtime;
        private TriadCharacter hider;
        private TriadCharacter seeker;
        private TriadCharacter mimic;
        private Text report;
        private int solo = -1;
        private int collidersAtStart;
        private Vector3 focus;
        private Vector3 facing = Vector3.right;

        public void Begin(TriadBootstrap bootstrap, MatchRuntime match, LevelBuilder level, SoundBank sounds, int seed)
        {
            game = bootstrap;
            runtime = match;
            runtime.Prepare(CreateConfig(), seed, level, sounds);

            MimicPersonalityProfile actor = new MimicPersonalityProfile
            {
                personality = MimicPersonality.FriendlyImpostor,
                observeSeconds = 2f, observeDistance = 6f, patienceSeconds = 9f, followDistance = 2.4f,
                needsIsolatedPrey = false, voiceInterval = 5f
            };
            seeker = runtime.SpawnBotAt("SEEKER", Faction.Seekers, Spot(9, 5), 250f, null);
            mimic = runtime.SpawnBotAt("MIMIC", Faction.Mimics, Spot(4, 6), 80f, actor);
            hider = runtime.SpawnBotAt("HIDER", Faction.Hiders, Spot(2, 3), 120f, null);
            mimic.GetComponent<BotBrain>().PatrolAnchor = seeker.transform;
            hider.GetComponent<BotBrain>().PatrolAnchor = mimic.transform;
            seeker.GetComponent<BotBrain>().Held = true;
            hider.GetComponent<BotBrain>().Held = true;

            level.AttachMatch(runtime);
            runtime.Simulation.Match.Begin();
            collidersAtStart = mimic.GetComponentsInChildren<Collider>(true).Length;
            focus = mimic.Position;
            CreateCameras();
            CreateOverlay();
        }

        private static GameConfig CreateConfig()
        {
            GameConfig config = new GameConfig();
            config.match.playersPerTeam = 1;
            config.match.teamAssignmentSeconds = 0.1f;
            config.match.preparationSeconds = 0.1f;
            config.match.matchSeconds = 3600f;
            config.match.respawnSeconds = 4f;
            config.match.teamWipeRespawnSeconds = 4f;
            config.pacing.stalemateSeconds = 100000f;
            config.pacing.campSeconds = 100000f;
            return config;
        }

        private static Vector3 Spot(int column, int row)
        {
            return new Vector3(BlacksiteLayout.CenterX(column), 0.05f, BlacksiteLayout.CenterZ(row));
        }

        private void CreateCameras()
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                GameObject instance = new GameObject("Observer Camera - " + Observers[i].ToString());
                instance.transform.SetParent(transform, false);
                cameras[i] = instance.AddComponent<Camera>();
                CameraSetup.Apply(cameras[i], Observers[i]);
                if (i == 0)
                {
                    instance.AddComponent<AudioListener>();
                }
            }
        }

        private void CreateOverlay()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform);
            for (int i = 0; i < captions.Length; i++)
            {
                float x = (i + 0.5f) / 3f;
                captions[i] = UiFactory.Label(canvas.transform, string.Empty, 24, FactionStyle.ColorOf(Observers[i]), TextAnchor.UpperCenter, new Vector2(x, 1f), new Vector2(0f, -20f), new Vector2(600f, 60f));
                captions[i].rectTransform.pivot = new Vector2(0.5f, 1f);
            }

            UiFactory.Box(canvas.transform, "Shade", UiFactory.Shade, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 230f));
            report = UiFactory.Label(canvas.transform, string.Empty, 20, UiFactory.Ink, TextAnchor.UpperLeft, new Vector2(0f, 0f), new Vector2(40f, 14f), new Vector2(1840f, 200f));
            report.supportRichText = true;
        }

        private void Update()
        {
            if (runtime == null)
            {
                return;
            }

            if (PlayerInputReader.PausePressed)
            {
                game.ReturnToMenu();
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    solo = i;
                }
            }

            if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                solo = -1;
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                BotBrain brain = hider.GetComponent<BotBrain>();
                brain.Held = !brain.Held;
            }

            UpdateOverlay();
        }

        private void LateUpdate()
        {
            if (runtime == null)
            {
                return;
            }

            focus = Vector3.Lerp(focus, mimic.Position, 1f - Mathf.Exp(-5f * Time.deltaTime));
            for (int i = 0; i < cameras.Length; i++)
            {
                bool shown = solo < 0 || solo == i;
                cameras[i].enabled = shown;
                cameras[i].rect = solo < 0 ? new Rect(i / 3f, 0f, 1f / 3f, 1f) : new Rect(0f, 0f, 1f, 1f);
                if (shown)
                {
                    PlaceCamera(cameras[i].transform, i);
                }
            }
        }

        /// <summary>
        /// Split view: the same spot for all three, so only the observer differs. Single
        /// view: the actual eyes of the Hider or Seeker, or over the Mimic's shoulder.
        /// </summary>
        private void PlaceCamera(Transform view, int index)
        {
            TriadCharacter owner = index == 0 ? hider : seeker;
            if (solo >= 0 && index < 2 && owner.IsAlive)
            {
                view.position = owner.EyePosition + owner.transform.forward * 0.3f;
                view.LookAt(mimic.ChestPosition);
                return;
            }

            Vector3 lookAt = focus + Vector3.up * 1.15f;
            facing = Vector3.Lerp(facing, mimic.transform.forward, 1f - Mathf.Exp(-0.8f * Time.deltaTime));
            Vector3 position = focus + facing * 2.1f + new Vector3(facing.z, 0f, facing.x * -1f) * 1.2f + Vector3.up * 1.6f;
            position.x = Mathf.Clamp(position.x, BlacksiteLayout.CenterX(2) - 0.6f, BlacksiteLayout.CenterX(11) + 0.6f);
            position.z = Mathf.Clamp(position.z, BlacksiteLayout.CenterZ(8) - 0.6f, BlacksiteLayout.CenterZ(2) + 0.4f);
            view.position = position;
            view.LookAt(lookAt);
        }

        private void UpdateOverlay()
        {
            for (int i = 0; i < captions.Length; i++)
            {
                captions[i].text = solo < 0 || solo == i
                    ? "WHAT " + FactionStyle.NameOf(Observers[i]) + " SEE\n" + Describe(PerceptionResolver.ResolveAppearance(Observers[i], mimic.State.Faction))
                    : string.Empty;
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("DEVELOPER TEST - THE IMPOSTOR ENCOUNTER      1 Hider eyes   2 Seeker eyes   3 Mimic view   4 split view   H release or hold the Hider   Esc menu");
            text.AppendLine(RunChecks());
            text.AppendLine("Mimic is doing: " + mimic.GetComponent<BotBrain>().State.ToString()
                + "     wearing: " + (mimic.State.Disguise.IsActive ? mimic.State.Disguise.CopiedName : "-")
                + "     Hider: " + (hider.GetComponent<BotBrain>().Held ? "held, press H to let it hunt" : hider.GetComponent<BotBrain>().State.ToString()));
            text.AppendLine("This simulates three observers on one computer. It is not a multiplayer test.");
            report.text = text.ToString();
        }

        /// <summary>Looks at which renderers are really on, not at what they should be.</summary>
        private string RunChecks()
        {
            if (!mimic.IsAlive)
            {
                return "Mimic eliminated. Checks resume when it returns.";
            }

            FactionPerceptionController perception = mimic.Perception;
            perception.ShowTo(Faction.Hiders);
            bool forHider = perception.IsTrueFormRendered && !perception.IsSeekerFormRendered && !perception.IsFriendlyMarkRendered;
            perception.ShowTo(Faction.Seekers);
            bool forSeeker = !perception.IsTrueFormRendered && perception.IsSeekerFormRendered && !perception.IsFriendlyMarkRendered;
            bool copied = !mimic.State.Disguise.IsActive || perception.SeekerLook.Equals(CharacterLook.For(mimic.State.Disguise.CopiedId, Faction.Seekers));
            perception.ShowTo(Faction.Mimics);
            bool forMimic = perception.IsTrueFormRendered && !perception.IsSeekerFormRendered && perception.IsFriendlyMarkRendered;

            bool identity = mimic.State.Faction == Faction.Mimics;
            bool combat = FactionRelations.CanEliminate(hider.State.Faction, mimic.State.Faction)
                && FactionRelations.CanEliminate(seeker.State.Faction, hider.State.Faction)
                && FactionRelations.CanEliminate(mimic.State.Faction, seeker.State.Faction)
                && !FactionRelations.CanEliminate(seeker.State.Faction, mimic.State.Faction);
            bool colliders = mimic.GetComponentsInChildren<Collider>(true).Length <= collidersAtStart;

            return Line("Hider sees true Mimic", forHider) + Line("Seeker sees a Seeker", forSeeker) + Line("Copies the real Seeker's look", copied)
                + Line("Mimic sees friendly Mimic", forMimic) + "\n" + Line("True faction unchanged", identity) + Line("Combat rules unchanged", combat)
                + Line("No added colliders", colliders);
        }

        private static string Line(string label, bool passed)
        {
            return label + ": " + (passed ? "<color=#5CE08A>PASS</color>" : "<color=#FF5A4A>FAIL</color>") + "      ";
        }

        private static string Describe(PerceivedAppearance appearance)
        {
            switch (appearance)
            {
                case PerceivedAppearance.TrueMimic: return "TRUE MIMIC";
                case PerceivedAppearance.SeekerDisguise: return "ORDINARY SEEKER";
                case PerceivedAppearance.FriendlyMimic: return "FRIENDLY MIMIC";
                default: return "NORMAL";
            }
        }
    }
}
