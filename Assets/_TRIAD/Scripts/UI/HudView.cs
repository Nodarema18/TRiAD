using System.Collections.Generic;
using Triad.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>
    /// The in-game HUD. Everything it says about other players comes from
    /// FactionSeenBy or NameSeenBy, so it cannot expose a Mimic to a Seeker.
    /// </summary>
    public sealed class HudView
    {
        private const int FeedLines = 5;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private readonly MatchRuntime runtime;
        private readonly FirstPersonController controller;
        private readonly PlayerActions actions;
        private readonly RectTransform root;
        private readonly RectTransform healthFill;
        private readonly RectTransform staminaFill;
        private readonly RectTransform holdFill;
        private readonly Text clock;
        private readonly Text phase;
        private readonly Text scores;
        private readonly Text objective;
        private readonly AbilityCard primaryCard;
        private readonly AbilityCard secondaryCard;
        private readonly Text prompt;
        private readonly Text nameplate;
        private readonly Text announcement;
        private readonly Text caption;
        private readonly Text feed;
        private readonly Text hitText;
        private readonly Text disguiseText;
        private readonly Text deathText;
        private readonly Image deathShade;
        private readonly Text[] markers;
        private readonly List<string> feedEntries = new List<string>();
        private float announcementUntil;
        private float captionUntil;
        private float hitUntil;
        private float feedUntil;

        public HudView(Transform canvas, MatchRuntime runtime)
        {
            this.runtime = runtime;
            TriadCharacter local = runtime.LocalCharacter;
            controller = local.GetComponent<FirstPersonController>();
            actions = local.GetComponent<PlayerActions>();
            Faction faction = local.State.Faction;
            Color teamColor = FactionStyle.ColorOf(faction);

            root = UiFactory.Screen(canvas, "HUD");
            markers = new Text[runtime.Characters.Count];
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i] = UiFactory.Label(root, string.Empty, 16, UiFactory.Ink, TextAnchor.LowerCenter, BottomLeft, Vector2.zero, new Vector2(200f, 24f));
                markers[i].rectTransform.pivot = new Vector2(0.5f, 0f);
            }

            Image vignette = UiFactory.Fill(root, "Vignette", new Color(0f, 0f, 0f, 0.8f));
            vignette.sprite = UiFactory.VignetteSprite();
            vignette.raycastTarget = false;
            UiFactory.Box(root, "Crosshair", new Color(1f, 1f, 1f, 0.65f), Center, Vector2.zero, new Vector2(3f, 3f));

            // Bottom left: who you are and how you are doing.
            Image status = UiFactory.Card(root, "Status", teamColor, BottomLeft, new Vector2(32f, 32f), new Vector2(430f, 158f));
            Text team = UiFactory.Label(status.transform, FactionStyle.NameOf(faction), 26, teamColor, TextAnchor.UpperLeft, TopLeft, new Vector2(20f, -12f), new Vector2(200f, 32f));
            team.fontStyle = FontStyle.Bold;
            string duty = "HUNT " + FactionStyle.NameOf(FactionRelations.PreyOf(faction)) + "   HIDE FROM " + FactionStyle.NameOf(FactionRelations.PredatorOf(faction));
            UiFactory.Label(status.transform, duty, 14, UiFactory.Dim, TextAnchor.UpperRight, TopRight, new Vector2(-16f, -20f), new Vector2(290f, 20f));
            UiFactory.Label(status.transform, "HEALTH", 13, UiFactory.Dim, TextAnchor.UpperLeft, TopLeft, new Vector2(20f, -54f), new Vector2(80f, 18f));
            healthFill = UiFactory.Meter(status.transform, "Health", new Color(0.82f, 0.27f, 0.25f), TopLeft, new Vector2(100f, -57f), new Vector2(310f, 10f));
            UiFactory.Label(status.transform, "STAMINA", 13, UiFactory.Dim, TextAnchor.UpperLeft, TopLeft, new Vector2(20f, -76f), new Vector2(80f, 18f));
            staminaFill = UiFactory.Meter(status.transform, "Stamina", new Color(0.72f, 0.78f, 0.7f), TopLeft, new Vector2(100f, -80f), new Vector2(310f, 6f));
            objective = UiFactory.Label(status.transform, string.Empty, 16, UiFactory.Ink, TextAnchor.UpperLeft, TopLeft, new Vector2(20f, -102f), new Vector2(395f, 46f));

            // Bottom right: what you can do.
            primaryCard = new AbilityCard(root, "Q", AbilitySystem.PrimaryOf(faction), teamColor, new Vector2(-32f, 90f));
            secondaryCard = new AbilityCard(root, "F", AbilitySystem.SecondaryOf(faction), teamColor, new Vector2(-32f, 32f));
            disguiseText = UiFactory.Label(root, string.Empty, 17, FactionStyle.ColorOf(Faction.Mimics), TextAnchor.LowerRight, BottomRight, new Vector2(-34f, 150f), new Vector2(600f, 24f));
            prompt = UiFactory.Label(root, string.Empty, 20, UiFactory.Ink, TextAnchor.LowerRight, BottomRight, new Vector2(-34f, 182f), new Vector2(600f, 28f));
            holdFill = UiFactory.Meter(root, "Hold", new Color(0.35f, 0.8f, 0.95f), Center, new Vector2(0f, -44f), new Vector2(150f, 4f));

            // Top centre: the match.
            Image matchCard = UiFactory.Card(root, "Match", UiFactory.Dim, Top, new Vector2(0f, -20f), new Vector2(560f, 92f));
            clock = UiFactory.Label(matchCard.transform, string.Empty, 38, UiFactory.Ink, TextAnchor.UpperCenter, Top, new Vector2(0f, -6f), new Vector2(200f, 44f));
            phase = UiFactory.Label(matchCard.transform, string.Empty, 13, UiFactory.Dim, TextAnchor.UpperRight, TopRight, new Vector2(-16f, -22f), new Vector2(170f, 18f));
            scores = UiFactory.Label(matchCard.transform, string.Empty, 18, UiFactory.Ink, TextAnchor.LowerCenter, Bottom, new Vector2(0f, 12f), new Vector2(540f, 24f));
            scores.supportRichText = true;
            announcement = UiFactory.Label(root, string.Empty, 24, UiFactory.Ink, TextAnchor.UpperCenter, Top, new Vector2(0f, -140f), new Vector2(1300f, 34f));

            nameplate = UiFactory.Label(root, string.Empty, 18, UiFactory.Ink, TextAnchor.LowerCenter, Center, new Vector2(0f, 34f), new Vector2(500f, 24f));
            hitText = UiFactory.Label(root, string.Empty, 20, UiFactory.Ink, TextAnchor.UpperCenter, Center, new Vector2(0f, -62f), new Vector2(600f, 26f));
            caption = UiFactory.Label(root, string.Empty, 22, UiFactory.Ink, TextAnchor.LowerCenter, Bottom, new Vector2(0f, 120f), new Vector2(1000f, 30f));
            feed = UiFactory.Label(root, string.Empty, 18, UiFactory.Ink, TextAnchor.UpperRight, TopRight, new Vector2(-34f, -26f), new Vector2(520f, 150f));

            deathShade = UiFactory.Fill(root, "Death", new Color(0.03f, 0f, 0f, 0.9f));
            deathShade.raycastTarget = false;
            deathText = UiFactory.Label(deathShade.transform, string.Empty, 34, UiFactory.Ink, TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(1200f, 160f));

            runtime.Announced += ShowAnnouncement;
            runtime.LocalAttackResolved += ShowAttack;
            runtime.CharacterEliminated += ShowElimination;
            runtime.Voices.CaptionHeard += ShowCaption;
            runtime.Simulation.Scores.Awarded += ShowAward;
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }

        public void Refresh()
        {
            TriadCharacter local = runtime.LocalCharacter;
            Combatant state = local.State;
            MatchSimulation simulation = runtime.Simulation;
            float now = simulation.Now;

            UiFactory.SetMeter(healthFill, state.Health / state.MaxHealth);
            UiFactory.SetMeter(staminaFill, controller.Stamina.Fraction);
            clock.text = FormatTime(simulation.Match.ClockRemaining);
            clock.color = simulation.Match.State == MatchState.FinalMinute ? FactionStyle.ColorOf(Faction.Seekers) : UiFactory.Ink;
            phase.text = PhaseName(simulation.Match.State);
            scores.text = ScoreText(Faction.Hiders) + "     " + ScoreText(Faction.Seekers) + "     " + ScoreText(Faction.Mimics);
            objective.text = ObjectiveText(state.Faction);

            primaryCard.Refresh(simulation.Abilities, state.Id, now);
            secondaryCard.Refresh(simulation.Abilities, state.Id, now);
            disguiseText.text = DisguiseText(state, now);

            Interactable focus = actions.Focus;
            prompt.text = focus != null ? focus.PromptFor(local) : string.Empty;
            holdFill.parent.gameObject.SetActive(actions.HoldFraction > 0f);
            UiFactory.SetMeter(holdFill, actions.HoldFraction);

            deathShade.gameObject.SetActive(!state.IsAlive && !simulation.Match.IsOver);
            deathText.text = "ELIMINATED\nReturning in " + Mathf.CeilToInt(Mathf.Max(0f, state.RespawnAt - now));

            HideExpired(now);
            RefreshPeople(local);
        }

        private void HideExpired(float now)
        {
            if (now > announcementUntil)
            {
                announcement.text = string.Empty;
            }

            if (now > captionUntil)
            {
                caption.text = string.Empty;
            }

            if (now > hitUntil)
            {
                hitText.text = string.Empty;
            }

            if (now > feedUntil && feedEntries.Count > 0)
            {
                feedEntries.RemoveAt(0);
                feedUntil = now + 2f;
                feed.text = string.Join("\n", feedEntries);
            }
        }

        /// <summary>Name under the crosshair, tags over teammates and pulse reveals.</summary>
        private void RefreshPeople(TriadCharacter local)
        {
            Camera view = controller.ViewCamera;
            Faction self = local.State.Faction;
            string looking = string.Empty;
            float bestAngle = 4f;

            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].text = string.Empty;
                if (i >= runtime.Characters.Count)
                {
                    continue;
                }

                TriadCharacter other = runtime.Characters[i];
                if (other == local || !other.IsAlive || !local.IsAlive)
                {
                    continue;
                }

                // Allies are whoever looks like one. For Seekers that includes Mimics, and the
                // tags appear only in plain sight: a tag missing from one "teammate", or one
                // tracking a Mimic through walls, would both give the disguise away.
                Vector3 toOther = other.ChestPosition - view.transform.position;
                bool ally = other.State.FactionSeenBy(self) == self;
                bool inSight = HitDetection.HasLineOfSight(view.transform.position, other.ChestPosition);
                bool tagged = ally && (self != Faction.Seekers || (inSight && toOther.magnitude < 16f));
                bool revealed = other.IsRevealedTo(self);
                string seenName = other.State.NameSeenBy(self);
                if (tagged || revealed)
                {
                    PlaceMarker(markers[i], view, other, tagged ? seenName : "HIDER", other.State.FactionSeenBy(self));
                }

                float angle = Vector3.Angle(view.transform.forward, toOther);
                if (inSight && angle < bestAngle && toOther.magnitude < 16f)
                {
                    bestAngle = angle;
                    looking = tagged ? string.Empty : seenName;
                    nameplate.color = FactionStyle.ColorOf(other.State.FactionSeenBy(self));
                }
            }

            nameplate.text = looking;
        }

        private void PlaceMarker(Text marker, Camera view, TriadCharacter other, string label, Faction shown)
        {
            Vector3 screen = view.WorldToScreenPoint(other.Position + Vector3.up * 2.05f);
            if (screen.z <= 0f)
            {
                return;
            }

            float scale = root.lossyScale.x;
            marker.rectTransform.anchoredPosition = new Vector2(screen.x / scale, screen.y / scale);
            marker.text = label;
            marker.color = FactionStyle.ColorOf(shown);
        }

        private string ScoreText(Faction faction)
        {
            string color = ColorUtility.ToHtmlStringRGB(FactionStyle.ColorOf(faction));
            return "<color=#" + color + ">" + FactionStyle.NameOf(faction) + "  " + runtime.Simulation.Scores.TeamScore(faction) + "</color>";
        }

        private string ObjectiveText(Faction faction)
        {
            if (!runtime.Simulation.Match.CombatEnabled)
            {
                return "WAIT FOR THE DOORS TO OPEN";
            }

            ObjectiveStation nearest = null;
            float best = float.MaxValue;
            foreach (ObjectiveStation station in runtime.Level.Stations)
            {
                float distance = Vector3.Distance(station.StandPoint, runtime.LocalCharacter.Position);
                if (distance < best && runtime.Simulation.Objectives.IsAvailableTo(station.StationId, faction))
                {
                    best = distance;
                    nearest = station;
                }
            }

            return nearest != null
                ? "COLLECT DATA  (" + runtime.Simulation.Objectives.RemainingFor(faction) + " LEFT)\n" + nearest.AreaName + "  " + Mathf.RoundToInt(best) + " m"
                : "ALL DATA COLLECTED\nHUNT AND SURVIVE";
        }

        private string DisguiseText(Combatant state, float now)
        {
            if (!state.Disguise.IsActive)
            {
                return string.Empty;
            }

            float instability = state.Disguise.Instability(now, runtime.Config.disguise);
            string condition = instability <= 0f ? "STABLE" : instability < 0.6f ? "SLIPPING" : "IDENTITY CRISIS";
            return "SEEKERS SEE " + state.Disguise.CopiedName + "  -  " + condition;
        }

        private static string PhaseName(MatchState state)
        {
            switch (state)
            {
                case MatchState.TeamAssignment: return "ASSIGNING TEAMS";
                case MatchState.Preparation: return "PREPARATION";
                case MatchState.ActiveMatch: return "THE HUNT";
                case MatchState.FinalMinute: return "FINAL MINUTE";
                default: return string.Empty;
            }
        }

        private static string FormatTime(float seconds)
        {
            int whole = Mathf.CeilToInt(seconds);
            return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
        }

        private void ShowAnnouncement(string message)
        {
            announcement.text = message;
            announcementUntil = runtime.Simulation.Now + 4f;
        }

        private void ShowCaption(string speaker, string line)
        {
            caption.text = speaker + ":  " + line;
            captionUntil = runtime.Simulation.Now + 3.5f;
        }

        private void ShowAttack(AttackResult result)
        {
            if (result.FeedbackText.Length == 0)
            {
                return;
            }

            hitText.text = result.FeedbackText;
            hitUntil = runtime.Simulation.Now + 1f;
        }

        private void ShowElimination(Combatant attacker, Combatant victim)
        {
            // Names only the victim: naming the hunter would expose whose face was stolen.
            AddToFeed(victim.Name + " was eliminated");
        }

        private void ShowAward(Combatant scorer, ScoreReason reason, int points)
        {
            if (scorer == runtime.LocalCharacter.State)
            {
                AddToFeed("+" + points + "  " + ReasonText(reason));
            }
        }

        private void AddToFeed(string entry)
        {
            feedEntries.Add(entry);
            if (feedEntries.Count > FeedLines)
            {
                feedEntries.RemoveAt(0);
            }

            feedUntil = runtime.Simulation.Now + 6f;
            feed.text = string.Join("\n", feedEntries);
        }

        private static string ReasonText(ScoreReason reason)
        {
            switch (reason)
            {
                case ScoreReason.Elimination: return "Prey eliminated";
                case ScoreReason.SurviveEncounter: return "Encounter survived";
                case ScoreReason.EscapePredator: return "Predator escaped";
                case ScoreReason.Objective: return "Data collected";
                case ScoreReason.MimicDetection: return "Mimic exposed";
                case ScoreReason.Assist: return "Assist";
                default: return "Survived the round";
            }
        }
    }
}
