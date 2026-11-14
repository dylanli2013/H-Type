using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    internal static class Palette
    {
        public static readonly Color Space = new Color32(5, 11, 23, 255);
        public static readonly Color Panel = new Color32(14, 27, 45, 255);
        public static readonly Color Key = new Color32(24, 47, 68, 255);
        public static readonly Color Line = new Color32(45, 76, 99, 255);
        public static readonly Color White = new Color32(236, 246, 255, 255);
        public static readonly Color Muted = new Color32(159, 185, 209, 255);
        public static readonly Color Cyan = new Color32(110, 238, 241, 255);
        public static readonly Color Orange = new Color32(255, 157, 98, 255);
        public static readonly Color Red = new Color32(255, 126, 132, 255);
    }

    internal sealed class DefenseUI
    {
        private readonly TMP_FontAsset font;

        public DefenseUI(TMP_FontAsset font) => this.font = font;

        public static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        public static RectTransform Fill(Transform parent, string name) => Rect(parent, name, Vector2.zero, Vector2.one);

        public static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        public static Image Image(RectTransform rect, Color color, Sprite sprite = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public TextMeshProUGUI Text(RectTransform rect, string value, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        public TextMeshProUGUI Fit(RectTransform rect, string value, float size, Color color, bool bold = false)
        {
            var text = Text(rect, value, size, color, bold: bold);
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.6f;
            text.fontSizeMax = size;
            return text;
        }

        public Button Button(RectTransform rect, string label, Action click, bool primary = false, float size = 23)
        {
            var image = Image(rect, Color.white);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var normal = primary ? Palette.Cyan : Palette.Key;
            button.colors = new ColorBlock
            {
                normalColor = normal,
                highlightedColor = Color.Lerp(normal, Color.white, 0.21f),
                pressedColor = Color.Lerp(normal, Palette.Space, 0.28f),
                selectedColor = normal,
                disabledColor = Color.Lerp(Palette.Panel, Palette.Space, 0.3f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            button.onClick.AddListener(() => click());
            Fit(Rect(rect, "Label", Vector2.zero, Vector2.one, new Vector2(3, 0), new Vector2(-3, 0)),
                label, size, primary ? Palette.Space : Palette.White, true);
            return button;
        }
    }
}
