using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.CardPresentation
{
    public static class CardPresentationMiniGameUi
    {
        public static readonly Color Background = FromHex("#FFF7FA");
        public static readonly Color Card = FromHex("#FFFFFF");
        public static readonly Color SoftPink = FromHex("#FFE3EC");
        public static readonly Color MainPink = FromHex("#F47AA0");
        public static readonly Color Accent = FromHex("#E6336D");
        public static readonly Color DeepPink = FromHex("#C91855");
        public static readonly Color Button = FromHex("#F47AA0");
        public static readonly Color ButtonHover = FromHex("#E6336D");
        public static readonly Color ButtonPressed = FromHex("#C91855");
        public static readonly Color Ink = FromHex("#383238");
        public static readonly Color Muted = FromHex("#8F7F8A");
        public static readonly Color Disabled = FromHex("#E9CEDA");
        public static readonly Color Border = FromHex("#E9CEDA");
        public static readonly Color Success = FromHex("#76A88A");
        public static readonly Color Failure = FromHex("#C91855");
        public static readonly Color Echo = FromHex("#F7A9BF");

        private static Font _font;
        private static Sprite _roundedSprite;
        private static Sprite _circleSprite;

        public static Font Font
        {
            get
            {
                if (_font != null)
                {
                    return _font;
                }

                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Pretendard", "Malgun Gothic", "Apple SD Gothic Neo", "Arial" },
                    32);
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _font;
            }
        }

        public static RectTransform AddRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        public static Image AddPanel(
            string name,
            Transform parent,
            Color color,
            bool rounded = false,
            bool shadow = false)
        {
            var rect = AddRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            if (rounded)
            {
                image.sprite = RoundedSprite;
                image.type = Image.Type.Sliced;
            }

            if (shadow)
            {
                var effect = rect.gameObject.AddComponent<Shadow>();
                effect.effectColor = new Color(0.35f, 0.20f, 0.29f, 0.09f);
                effect.effectDistance = new Vector2(0f, -6f);
                effect.useGraphicAlpha = true;
            }

            return image;
        }

        public static Text AddText(
            string name,
            Transform parent,
            string value,
            int fontSize,
            TextAnchor alignment,
            Color color,
            FontStyle style = FontStyle.Normal)
        {
            var rect = AddRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, fontSize - 12);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        public static Button AddButton(
            string name,
            Transform parent,
            string label,
            int fontSize,
            Color normalColor,
            Color labelColor)
        {
            var panel = AddPanel(name, parent, normalColor, true, true);
            panel.raycastTarget = true;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            var colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = ButtonHover;
            colors.pressedColor = ButtonPressed;
            colors.selectedColor = normalColor;
            colors.disabledColor = new Color(Disabled.r, Disabled.g, Disabled.b, 0.65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            var text = AddText(name + " Label", panel.transform, label, fontSize, TextAnchor.MiddleCenter, labelColor, FontStyle.Bold);
            Stretch(text.rectTransform, 8f, 8f, 6f, 6f);
            return button;
        }

        public static Image AddCircle(string name, Transform parent, Color color)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = CircleSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return image;
        }

        public static RawImage AddPixelStripImage(
            string name,
            Transform parent,
            Texture2D texture,
            int panelIndex,
            float verticalStart = 0.28f,
            float verticalSize = 0.44f)
        {
            var rect = AddRect(name, parent);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.uvRect = PixelPanelUv(panelIndex, verticalStart, verticalSize);
            image.raycastTarget = false;
            image.color = Color.white;

            if (texture != null)
            {
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
            }

            return image;
        }

        public static Rect PixelPanelUv(int panelIndex, float verticalStart = 0.28f, float verticalSize = 0.44f)
        {
            const float panelWidth = 0.2f;
            const float gutter = 0.004f;
            var safeIndex = Mathf.Clamp(panelIndex, 0, 4);
            return new Rect(
                safeIndex * panelWidth + gutter,
                verticalStart,
                panelWidth - gutter * 2f,
                verticalSize);
        }

        public static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void StretchHorizontalFromTop(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void StretchHorizontalFromBottom(RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        public static void Center(RectTransform rect, Vector2 size, Vector2 offset)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }

        public static void Anchor(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        public static Color FromHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.magenta;
        }

        private static Sprite RoundedSprite
        {
            get
            {
                if (_roundedSprite == null)
                {
                    _roundedSprite = CreateRoundedSprite(64, 15);
                }

                return _roundedSprite;
            }
        }

        private static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    _circleSprite = CreateCircleSprite(64);
                }

                return _circleSprite;
            }
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Card Presentation Rounded UI",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var colors = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(radius - x, x - (size - radius - 1), 0);
                    var dy = Mathf.Max(radius - y, y - (size - radius - 1), 0);
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                    colors[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Card Presentation Circle UI",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var colors = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = center;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                    colors[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
