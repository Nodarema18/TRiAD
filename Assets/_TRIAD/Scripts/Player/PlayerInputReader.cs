using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Every key the game reads, in one place. Uses the built-in Input Manager so the
    /// project needs no input package; replace this class to change that.
    /// </summary>
    public static class PlayerInputReader
    {
        public static Vector2 Move
        {
            get
            {
                float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        public static Vector2 Look
        {
            get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); }
        }

        public static bool SprintHeld
        {
            get { return Input.GetKey(KeyCode.LeftShift); }
        }

        public static bool CrouchHeld
        {
            // C as well: in the Unity editor, Ctrl+W and Ctrl+S are editor shortcuts.
            get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C); }
        }

        public static bool JumpPressed
        {
            get { return Input.GetKeyDown(KeyCode.Space); }
        }

        public static bool InteractHeld
        {
            get { return Input.GetKey(KeyCode.E); }
        }

        public static bool InteractPressed
        {
            get { return Input.GetKeyDown(KeyCode.E); }
        }

        public static bool AttackPressed
        {
            get { return Input.GetMouseButtonDown(0); }
        }

        public static bool PrimaryPressed
        {
            get { return Input.GetKeyDown(KeyCode.Q); }
        }

        public static bool SecondaryPressed
        {
            get { return Input.GetKeyDown(KeyCode.F); }
        }

        public static bool FlashlightPressed
        {
            get { return Input.GetKeyDown(KeyCode.T); }
        }

        public static bool ScoreboardHeld
        {
            get { return Input.GetKey(KeyCode.Tab); }
        }

        public static bool PausePressed
        {
            get { return Input.GetKeyDown(KeyCode.Escape); }
        }
    }
}
