using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Decides which screen is showing and who owns the mouse.</summary>
    public sealed class UiRoot : MonoBehaviour
    {
        private TriadBootstrap game;
        private Canvas canvas;
        private MenuView menu;
        private MatchRuntime runtime;
        private FirstPersonController controller;
        private HudView hud;
        private ScoreTableView table;
        private PauseView pause;
        private bool paused;
        private bool showingResults;

        public void Build(TriadBootstrap bootstrap)
        {
            game = bootstrap;
            canvas = UiFactory.CreateCanvas(transform);
            menu = new MenuView(canvas.transform, game);
            menu.SetVisible(false);
        }

        public void ShowMenu()
        {
            menu.SetVisible(true);
            SetCursorFree(true);
        }

        public void HideMenu()
        {
            menu.SetVisible(false);
        }

        public void ShowMatch(MatchRuntime match)
        {
            menu.SetVisible(false);
            runtime = match;
            controller = match.LocalCharacter.GetComponent<FirstPersonController>();
            hud = new HudView(canvas.transform, match);
            table = new ScoreTableView(canvas.transform, match, game);
            pause = new PauseView(canvas.transform, game, Resume);
            SetCursorFree(false);
        }

        private void Update()
        {
            if (runtime == null || showingResults)
            {
                return;
            }

            if (runtime.Simulation.Match.State == MatchState.Results)
            {
                ShowResults();
                return;
            }

            if (PlayerInputReader.PausePressed)
            {
                SetPaused(!paused);
            }

            bool showTable = PlayerInputReader.ScoreboardHeld && !paused;
            table.SetVisible(showTable);
            if (showTable)
            {
                table.ShowLive();
            }

            hud.SetVisible(!paused && !showTable);
            hud.Refresh();
        }

        private void ShowResults()
        {
            showingResults = true;
            SetPaused(false);
            controller.InputEnabled = false;
            hud.SetVisible(false);
            table.SetVisible(true);
            table.ShowResults(runtime.Simulation.Result);
            SetCursorFree(true);
        }

        private void Resume()
        {
            SetPaused(false);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            pause.SetVisible(value);
            controller.InputEnabled = !value;
            SetCursorFree(value);
        }

        private static void SetCursorFree(bool free)
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
