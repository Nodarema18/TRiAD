using UnityEngine;
using UnityEngine.Events;

namespace Triad.Game
{
    /// <summary>Esc menu. Pausing stops the clock because this build is single-machine.</summary>
    public sealed class PauseView
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private readonly RectTransform root;

        public PauseView(Transform canvas, TriadBootstrap game, UnityAction resume)
        {
            root = UiFactory.Screen(canvas, "Pause");
            UiFactory.Fill(root, "Shade", UiFactory.Shade).raycastTarget = false;
            Vector2 size = new Vector2(420f, 58f);
            UiFactory.Label(root, "PAUSED", 56, UiFactory.Ink, TextAnchor.MiddleCenter, Center, new Vector2(0f, 230f), new Vector2(800f, 70f));
            UiFactory.TextButton(root, "RESUME", Center, new Vector2(0f, 130f), size, resume);
            SettingsControls.Build(root, new Vector2(0.5f, 0.5f), new Vector2(-210f, 50f));
            UiFactory.TextButton(root, "RETURN TO MENU", Center, new Vector2(0f, -110f), size, game.ReturnToMenu);
            string controls = "WASD move    Shift sprint    Ctrl or C crouch    Space jump    E use    Click attack    Q / F abilities    T flashlight    Tab scores";
            UiFactory.Label(root, controls, 20, UiFactory.Dim, TextAnchor.MiddleCenter, Center, new Vector2(0f, -200f), new Vector2(1500f, 30f));
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }
    }
}
