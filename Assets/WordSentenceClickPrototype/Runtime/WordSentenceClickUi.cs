using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    internal static class WordSentenceClickUi
    {
        public static readonly Color Ink = new Color(0.08f, 0.09f, 0.12f, 1f);
        public static readonly Color Panel = new Color(0.12f, 0.13f, 0.17f, 0.94f);
        public static readonly Color Accent = new Color(0.95f, 0.16f, 0.25f, 1f);
        public static readonly Color Gold = new Color(1f, 0.72f, 0.22f, 1f);
        public static readonly Color Paper = new Color(0.95f, 0.95f, 0.9f, 1f);

        private static Font _font;
        private static Font _lightFont;
        private static Sprite _roundedSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;
        private static Sprite _softCircleSprite;
        private static Sprite _titleGradientSprite;

        public static Font Font
        {
            get
            {
                if (_font != null)
                {
                    return _font;
                }

                _font = Resources.Load<Font>("Fonts/Maplestory Bold");
                if (_font != null)
                {
                    return _font;
                }

                _font = Font.CreateDynamicFontFromOSFont(
                    new[]
                    {
                        "Maplestory OTF Bold",
                        "Maplestory Bold",
                        "MapleStory Bold",
                        "Malgun Gothic",
                        "Arial",
                        "Segoe UI"
                    },
                    32);
                if (_font != null)
                {
                    return _font;
                }

                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }

                return _font;
            }
        }

        public static Font LightFont
        {
            get
            {
                if (_lightFont != null)
                {
                    return _lightFont;
                }

                _lightFont = Resources.Load<Font>("Fonts/Maplestory Light");
                if (_lightFont != null)
                {
                    return _lightFont;
                }

                return Font;
            }
        }

        public static RectTransform AddRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.localScale = Vector3.one;
            return rectTransform;
        }

        public static Image AddPanel(string name, Transform parent, Color color)
        {
            var rect = AddRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Image AddRoundedPanel(string name, Transform parent, Color color)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = RoundedSprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Image AddPillPanel(string name, Transform parent, Color color)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = PillSprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Image AddCircle(string name, Transform parent, Color color, bool soft = false)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = soft ? SoftCircleSprite : CircleSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return image;
        }

        public static Image AddTitleGradient(string name, Transform parent)
        {
            var image = AddPanel(name, parent, Color.white);
            image.sprite = TitleGradientSprite;
            image.type = Image.Type.Simple;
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
            text.resizeTextMinSize = Mathf.Max(10, fontSize - 10);
            text.resizeTextMaxSize = fontSize;
            return text;
        }

        public static void UseLightFont(Text text)
        {
            if (text != null)
            {
                text.font = LightFont;
            }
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

        public static bool TryGetPrimaryClick(out Vector2 screenPosition)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }

            if (Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            screenPosition = default;
            return false;
        }

        public static bool TryGetPrimaryPointer(out Vector2 screenPosition)
        {
            if (Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.isPressed)
            {
                screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            if (Mouse.current != null)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }

            screenPosition = default;
            return false;
        }

        private static Sprite RoundedSprite
        {
            get
            {
                if (_roundedSprite == null)
                {
                    _roundedSprite = CreateRoundedSprite(96, 96, 28, 26);
                }

                return _roundedSprite;
            }
        }

        private static Sprite PillSprite
        {
            get
            {
                if (_pillSprite == null)
                {
                    _pillSprite = CreateRoundedSprite(128, 64, 32, 30);
                }

                return _pillSprite;
            }
        }

        private static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    _circleSprite = CreateCircleSprite(96, false);
                }

                return _circleSprite;
            }
        }

        private static Sprite SoftCircleSprite
        {
            get
            {
                if (_softCircleSprite == null)
                {
                    _softCircleSprite = CreateCircleSprite(128, true);
                }

                return _softCircleSprite;
            }
        }

        private static Sprite TitleGradientSprite
        {
            get
            {
                if (_titleGradientSprite == null)
                {
                    _titleGradientSprite = CreateTitleGradientSprite();
                }

                return _titleGradientSprite;
            }
        }

        private static Sprite CreateRoundedSprite(int width, int height, int radius, int border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[width * height];
            var clear = new Color(1f, 1f, 1f, 0f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var nearestX = Mathf.Clamp(x, radius, width - radius - 1);
                    var nearestY = Mathf.Clamp(y, radius, height - radius - 1);
                    var dx = x - nearestX;
                    var dy = y - nearestY;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = Mathf.Clamp01(radius + 0.5f - distance);
                    pixels[y * width + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static Sprite CreateCircleSprite(int size, bool soft)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var radius = size * 0.46f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var alpha = soft
                        ? Mathf.Clamp01((radius - distance) / (size * 0.18f))
                        : Mathf.Clamp01(radius + 0.5f - distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateTitleGradientSprite()
        {
            const int width = 256;
            const int height = 256;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[width * height];
            var top = new Color(1f, 0.93f, 0.99f, 1f);
            var middle = new Color(0.9f, 0.98f, 1f, 1f);
            var bottom = new Color(1f, 0.88f, 0.77f, 1f);

            for (var y = 0; y < height; y++)
            {
                var vertical = (float)y / (height - 1);
                var baseColor = vertical < 0.55f
                    ? Color.Lerp(bottom, middle, vertical / 0.55f)
                    : Color.Lerp(middle, top, (vertical - 0.55f) / 0.45f);

                for (var x = 0; x < width; x++)
                {
                    var horizontal = (float)x / (width - 1);
                    var glow = Mathf.Sin((horizontal * 2.4f + vertical * 1.7f) * Mathf.PI) * 0.025f;
                    pixels[y * width + x] = baseColor + new Color(glow, glow, glow, 0f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
