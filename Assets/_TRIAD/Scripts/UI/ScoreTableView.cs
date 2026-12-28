using System.Collections.Generic;
using System.Text;
using Triad.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>The Tab scoreboard, and the full results screen after the match.</summary>
    public sealed class ScoreTableView
    {
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly string[] Headers = { "PLAYER", "POINTS", "ELIMINATIONS", "ASSISTS", "ESCAPES", "DETECTIONS", "DATA", "ALIVE" };
        private static readonly float[] ColumnX = { -640f, -350f, -180f, 0f, 150f, 310f, 460f, 590f };

        private readonly MatchRuntime runtime;
        private readonly RectTransform root;
        private readonly Text title;
        private readonly Text totals;
        private readonly Text[] columns;
        private readonly RectTransform buttons;

        public ScoreTableView(Transform canvas, MatchRuntime runtime, TriadBootstrap game)
        {
            this.runtime = runtime;
            root = UiFactory.Screen(canvas, "Score Table");
            UiFactory.Fill(root, "Shade", UiFactory.Shade).raycastTarget = false;
            title = UiFactory.Label(root, string.Empty, 64, UiFactory.Ink, TextAnchor.UpperCenter, Top, new Vector2(0f, -70f), new Vector2(1500f, 80f));
            title.fontStyle = FontStyle.Bold;
            totals = UiFactory.Label(root, string.Empty, 32, UiFactory.Ink, TextAnchor.UpperCenter, Top, new Vector2(0f, -160f), new Vector2(1500f, 44f));

            columns = new Text[Headers.Length];
            for (int i = 0; i < Headers.Length; i++)
            {
                TextAnchor alignment = i == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperCenter;
                float x = i == 0 ? ColumnX[i] + 130f : ColumnX[i];
                UiFactory.Label(root, Headers[i], 18, UiFactory.Dim, alignment, Top, new Vector2(x, -240f), new Vector2(260f, 26f));
                columns[i] = UiFactory.Label(root, string.Empty, 26, UiFactory.Ink, alignment, Top, new Vector2(x, -276f), new Vector2(260f, 560f));
                columns[i].lineSpacing = 1.25f;
            }

            buttons = UiFactory.Screen(root, "Buttons");
            Vector2 bottom = new Vector2(0.5f, 0f);
            UiFactory.TextButton(buttons, "PLAY AGAIN", bottom, new Vector2(-190f, 70f), new Vector2(340f, 62f), game.PlayAgain);
            UiFactory.TextButton(buttons, "RETURN TO MENU", bottom, new Vector2(190f, 70f), new Vector2(340f, 62f), game.ReturnToMenu);
            root.gameObject.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }

        public void ShowLive()
        {
            buttons.gameObject.SetActive(false);
            title.text = "SCOREBOARD";
            title.color = UiFactory.Ink;
            ScoreSystem scores = runtime.Simulation.Scores;
            FillTotals(scores.TeamScore(Faction.Hiders), scores.TeamScore(Faction.Seekers), scores.TeamScore(Faction.Mimics));

            // During the match only your own team is listed. Other teams' figures would
            // let players work out who is who.
            FillRows(runtime.LocalCharacter.State.Faction);
        }

        public void ShowResults(MatchResult result)
        {
            buttons.gameObject.SetActive(true);
            title.text = result.Winner == Faction.None ? "DRAW" : FactionStyle.NameOf(result.Winner) + " WIN";
            title.color = FactionStyle.ColorOf(result.Winner);
            FillTotals(result.HiderScore, result.SeekerScore, result.MimicScore);
            FillRows(Faction.None);
        }

        private void FillTotals(int hiders, int seekers, int mimics)
        {
            totals.text = Total(Faction.Hiders, hiders) + "        " + Total(Faction.Seekers, seekers) + "        " + Total(Faction.Mimics, mimics);
        }

        private static string Total(Faction faction, int score)
        {
            return Colored(faction, FactionStyle.NameOf(faction) + "  " + score);
        }

        private static string Colored(Faction faction, string content)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(FactionStyle.ColorOf(faction)) + ">" + content + "</color>";
        }

        /// <param name="only">Faction.None lists everybody.</param>
        private void FillRows(Faction only)
        {
            List<Combatant> rows = new List<Combatant>();
            Roster roster = runtime.Simulation.Roster;
            for (int i = 0; i < roster.Count; i++)
            {
                if (only == Faction.None || roster.At(i).Faction == only)
                {
                    rows.Add(roster.At(i));
                }
            }

            rows.Sort((a, b) => b.Stats.Points.CompareTo(a.Stats.Points));

            StringBuilder[] cells = new StringBuilder[columns.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = new StringBuilder();
            }

            foreach (Combatant row in rows)
            {
                PlayerStats stats = row.Stats;
                bool isLocal = row == runtime.LocalCharacter.State;
                cells[0].AppendLine(Colored(row.Faction, isLocal ? row.Name + "  (you)" : row.Name));
                cells[1].AppendLine(stats.Points.ToString());
                cells[2].AppendLine(stats.Eliminations.ToString());
                cells[3].AppendLine(stats.Assists.ToString());
                cells[4].AppendLine(stats.Escapes.ToString());
                cells[5].AppendLine(stats.Detections.ToString());
                cells[6].AppendLine(stats.Objectives.ToString());
                int seconds = Mathf.FloorToInt(stats.SecondsAlive);
                cells[7].AppendLine((seconds / 60) + ":" + (seconds % 60).ToString("00"));
            }

            for (int i = 0; i < columns.Length; i++)
            {
                columns[i].text = cells[i].ToString();
            }
        }
    }
}
