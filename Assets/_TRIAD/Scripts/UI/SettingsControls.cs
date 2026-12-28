using System;
using UnityEngine;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>Mouse and volume steppers, shared by the main menu and the pause menu.</summary>
    public static class SettingsControls
    {
        /// <param name="position">Left edge of the first row, relative to the anchor.</param>
        public static void Build(Transform parent, Vector2 anchor, Vector2 position)
        {
            Stepper(parent, anchor, position, () => "MOUSE  " + SessionOptions.MouseSensitivity.ToString("0.00"),
                step => SessionOptions.MouseSensitivity += step * 0.25f);
            Stepper(parent, anchor, position + new Vector2(0f, -72f), () => "VOLUME  " + Mathf.RoundToInt(SessionOptions.Volume * 100f) + "%",
                step => SessionOptions.Volume += step * 0.1f);
        }

        private static void Stepper(Transform parent, Vector2 anchor, Vector2 position, Func<string> describe, Action<float> change)
        {
            Text label = UiFactory.Label(parent, describe(), 26, UiFactory.Ink, TextAnchor.MiddleCenter, anchor, Offset(position, anchor, 70f, 280f), new Vector2(280f, 58f));
            UiFactory.TextButton(parent, "-", anchor, Offset(position, anchor, 0f, 58f), new Vector2(58f, 58f), () =>
            {
                change(-1f);
                label.text = describe();
            });
            UiFactory.TextButton(parent, "+", anchor, Offset(position, anchor, 362f, 58f), new Vector2(58f, 58f), () =>
            {
                change(1f);
                label.text = describe();
            });
        }

        /// <summary>UiFactory pivots on the anchor, so shift by that share of the width.</summary>
        private static Vector2 Offset(Vector2 rowLeft, Vector2 anchor, float x, float width)
        {
            return rowLeft + new Vector2(x + anchor.x * width, 0f);
        }
    }
}
