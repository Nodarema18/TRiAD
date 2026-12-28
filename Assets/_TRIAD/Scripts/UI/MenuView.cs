using Triad.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>Main menu, team choice and settings.</summary>
    public sealed class MenuView
    {
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 ButtonSize = new Vector2(420f, 58f);

        private readonly RectTransform root;
        private readonly RectTransform mainPage;
        private readonly RectTransform teamPage;
        private readonly RectTransform settingsPage;

        public MenuView(Transform canvas, TriadBootstrap game)
        {
            root = UiFactory.Screen(canvas, "Menu");
            UiFactory.Fill(root, "Shade", new Color(0f, 0f, 0f, 0.62f)).raycastTarget = false;
            Text title = UiFactory.Label(root, "TRIAD", 132, UiFactory.Ink, TextAnchor.MiddleLeft, Left, new Vector2(140f, 330f), new Vector2(1100f, 150f));
            title.fontStyle = FontStyle.Bold;
            UiFactory.Label(root, "HUNT OR HIDE", 44, FactionStyle.ColorOf(Faction.Seekers), TextAnchor.MiddleLeft, Left, new Vector2(146f, 236f), new Vector2(1100f, 60f));
            UiFactory.Label(root, "Trust no one. Hunt someone. Fear everyone.", 24, UiFactory.Dim, TextAnchor.MiddleLeft, Left, new Vector2(146f, 190f), new Vector2(1100f, 40f));

            mainPage = UiFactory.Screen(root, "Main Page");
            teamPage = UiFactory.Screen(root, "Team Page");
            settingsPage = UiFactory.Screen(root, "Settings Page");

            Item(mainPage, "PLAY", 0, () => Show(teamPage));
            Item(mainPage, "HOST GAME  (not built yet)", 1, null);
            Item(mainPage, "JOIN GAME  (not built yet)", 2, null);
            Item(mainPage, "SETTINGS", 3, () => Show(settingsPage));
            Item(mainPage, "EXIT", 4, game.Quit);

            Team(Faction.Hiders, 0, game, "Hunt Mimics. Hide from Seekers.");
            Team(Faction.Seekers, 1, game, "Hunt Hiders. Hide from Mimics.");
            Team(Faction.Mimics, 2, game, "Hunt Seekers. Hide from Hiders.");
            Item(teamPage, "ANY TEAM", 3, () => game.StartMatch(Faction.None));
            Item(teamPage, "BACK", 4, () => Show(mainPage));

            SettingsControls.Build(settingsPage, Left, new Vector2(140f, 90f));
            Item(settingsPage, "BACK", 4, () => Show(mainPage));
            if (DeveloperTools.Available)
            {
                Item(mainPage, "DEV: IMPOSTOR ENCOUNTER", 5, game.StartEncounter);
            }

            Show(mainPage);
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }

        private void Show(RectTransform page)
        {
            mainPage.gameObject.SetActive(page == mainPage);
            teamPage.gameObject.SetActive(page == teamPage);
            settingsPage.gameObject.SetActive(page == settingsPage);
        }

        private void Team(Faction faction, int index, TriadBootstrap game, string summary)
        {
            Item(teamPage, FactionStyle.NameOf(faction), index, () => game.StartMatch(faction));
            UiFactory.Label(teamPage, summary, 24, FactionStyle.ColorOf(faction), TextAnchor.MiddleLeft, Left, new Vector2(590f, RowY(index)), new Vector2(700f, 58f));
        }

        private static void Item(RectTransform page, string label, int index, UnityAction action)
        {
            UiFactory.TextButton(page, label, Left, new Vector2(140f, RowY(index)), ButtonSize, action);
        }

        private static float RowY(int index)
        {
            return 90f - index * 72f;
        }
    }
}
