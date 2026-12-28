using Triad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Triad.Game
{
    /// <summary>
    /// The only component the scene needs. Builds the facility, shows the menu and
    /// starts a match. Everything else is created from code.
    /// </summary>
    public sealed class TriadBootstrap : MonoBehaviour
    {
        [Tooltip("0 picks a new seed every match.")]
        [SerializeField] private int seed;

        private GameConfig config;
        private LevelBuilder level;
        private SoundBank sounds;
        private UiRoot ui;
        private Camera menuCamera;
        private MatchRuntime runtime;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioListener.volume = SessionOptions.Volume;
            config = GameConfigAsset.Load();
            sounds = new SoundBank();

            GameObject levelObject = new GameObject("BLACKSITE-13");
            level = levelObject.AddComponent<LevelBuilder>();
            level.Build(config, sounds);

            GameObject uiObject = new GameObject("UI");
            ui = uiObject.AddComponent<UiRoot>();
            ui.Build(this);

            CreateMenuCamera();

            if (SessionOptions.StartImmediately)
            {
                SessionOptions.StartImmediately = false;
                StartMatch(SessionOptions.PreferredFaction);
            }
            else
            {
                ui.ShowMenu();
            }
        }

        public void StartMatch(Faction preferred)
        {
            if (runtime != null)
            {
                return;
            }

            SessionOptions.PreferredFaction = preferred;
            CreateRuntime();
            runtime.Begin(config, NextSeed(), level, sounds, preferred);
            ui.ShowMatch(runtime);
        }

        /// <summary>Starts "The Impostor Encounter". Does nothing in release builds.</summary>
        public void StartEncounter()
        {
            if (runtime != null || !DeveloperTools.Available)
            {
                return;
            }

            CreateRuntime();
            ui.HideMenu();
            gameObject.AddComponent<ImpostorEncounter>().Begin(this, runtime, level, sounds, NextSeed());
        }

        private void CreateRuntime()
        {
            // Off at once, so the menu camera stops counting as a point of view this frame.
            menuCamera.gameObject.SetActive(false);
            Destroy(menuCamera.gameObject);
            GameObject runtimeObject = new GameObject("Match");
            runtime = runtimeObject.AddComponent<MatchRuntime>();
        }

        private int NextSeed()
        {
            return seed != 0 ? seed : System.Environment.TickCount;
        }

        public void PlayAgain()
        {
            SessionOptions.StartImmediately = true;
            Reload();
        }

        public void ReturnToMenu()
        {
            SessionOptions.StartImmediately = false;
            Reload();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void CreateMenuCamera()
        {
            GameObject cameraObject = new GameObject("Menu Camera");
            menuCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            CameraSetup.Apply(menuCamera, Faction.None);

            // Looks across the lobby.
            float x = BlacksiteLayout.CenterX(16);
            float z = BlacksiteLayout.CenterZ(15);
            cameraObject.transform.position = new Vector3(x, 2.4f, z);
            Vector3 lookAt = new Vector3(BlacksiteLayout.CenterX(23), 1f, BlacksiteLayout.CenterZ(11));
            cameraObject.transform.LookAt(lookAt);
        }
    }
}
