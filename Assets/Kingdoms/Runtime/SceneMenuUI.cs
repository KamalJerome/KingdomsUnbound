using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingdoms
{
    static class SceneMenuUI
    {
        public static readonly Color Gold = new(.77f, .58f, .31f), Cream = new(1, .93f, .78f),
            Dark = new(.115f, .083f, .067f), Wine = new(.35f, .09f, .115f);

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Surface(RectTransform rect, Color color, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static TextMeshProUGUI Label(RectTransform rect, TMP_FontAsset font, string text, float size)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Cream;
            label.raycastTarget = false;
            return label;
        }

        public static RawImage Art(RectTransform rect, Texture2D texture, Color tint)
        {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = tint;
            image.raycastTarget = false;
            if (texture)
            {
                var aspect = rect.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = (float)texture.width / texture.height;
            }
            return image;
        }

        public static Button Button(RectTransform rect, Action action, Color background)
        {
            var image = Surface(rect, Color.white, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = background;
            colors.highlightedColor = Color.Lerp(background, Gold, .27f);
            colors.pressedColor = Gold;
            colors.fadeDuration = 0;
            button.colors = colors;
            image.canvasRenderer.SetColor(background);
            button.onClick.AddListener(() =>
            {
                var sound = rect.GetComponentInParent<KingdomAudio>();
                if (sound) sound.Click();
                action();
            });
            return button;
        }
    }
}
