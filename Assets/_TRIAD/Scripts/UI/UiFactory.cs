using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>Builds uGUI elements from code, all in one style.</summary>
    public static class UiFactory
    {
        public static readonly Color Ink = new Color(0.86f, 0.89f, 0.88f);
        public static readonly Color Dim = new Color(0.5f, 0.54f, 0.54f);
        public static readonly Color Shade = new Color(0.015f, 0.02f, 0.025f, 0.88f);
        public static readonly Color ButtonColor = new Color(0.1f, 0.12f, 0.13f, 0.95f);

        private static Font font;
        private static Sprite vignette;

        public static Canvas CreateCanvas(Transform parent)
        {
            GameObject instance = new GameObject("Canvas");
            instance.transform.SetParent(parent, false);
            Canvas canvas = instance.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = instance.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            instance.AddComponent<GraphicRaycaster>();

            GameObject events = new GameObject("EventSystem");
            events.transform.SetParent(parent, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
            return canvas;
        }

        /// <summary>An invisible container that fills its parent.</summary>
        public static RectTransform Screen(Transform parent, string name)
        {
            GameObject instance = new GameObject(name, typeof(RectTransform));
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Stretch(rect);
            return rect;
        }

        public static Image Fill(Transform parent, string name, Color color)
        {
            RectTransform rect = Screen(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <param name="anchor">Position on the parent, 0-1 on both axes. Also used as the pivot.</param>
        public static Image Box(Transform parent, string name, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Fill(parent, name, color);
            Place(image.rectTransform, anchor, position, size);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A see-through panel with a thin coloured edge.</summary>
        public static Image Card(Transform parent, string name, Color edge, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image card = Box(parent, name, new Color(0.02f, 0.028f, 0.034f, 0.58f), anchor, position, size);
            Color line = new Color(edge.r, edge.g, edge.b, 0.85f);
            Box(card.transform, "Edge", line, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, size.y));
            return card;
        }

        /// <summary>Darkened screen edges, clear in the middle.</summary>
        public static Sprite VignetteSprite()
        {
            if (vignette == null)
            {
                Texture2D texture = TextureFactory.Radial("Vignette", 0f, 0.75f, 3.2f);
                vignette = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }

            return vignette;
        }

        public static Text Label(Transform parent, string content, int size, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 area)
        {
            RectTransform rect = Screen(parent, "Label");
            Place(rect, anchor, position, area);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = LoadFont();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button TextButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, UnityAction onClick)
        {
            Image image = Box(parent, "Button " + label, Color.white, anchor, position, size);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.selectedColor = ButtonColor;
            colors.highlightedColor = new Color(0.3f, 0.08f, 0.08f, 1f);
            colors.pressedColor = new Color(0.5f, 0.1f, 0.1f, 1f);
            colors.disabledColor = new Color(0.07f, 0.08f, 0.085f, 0.8f);
            button.colors = colors;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            else
            {
                button.interactable = false;
            }

            Color ink = onClick != null ? Ink : Dim;
            Text text = Label(image.transform, label, 26, ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Stretch(text.rectTransform);
            return button;
        }

        /// <summary>A horizontal meter. Drive it with SetMeter.</summary>
        public static RectTransform Meter(Transform parent, string name, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image back = Box(parent, name, new Color(0f, 0f, 0f, 0.6f), anchor, position, size);
            Image fill = Fill(back.transform, "Fill", color);
            fill.raycastTarget = false;
            return fill.rectTransform;
        }

        public static void SetMeter(RectTransform fill, float fraction)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static Font LoadFont()
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return font;
        }
    }
}
