using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.CardPresentation
{
    public static class CardPresentationMiniGameUi
    {
        // Shared with the title logo and its pink title-screen gradient.
        public static readonly Color Background = FromHex("#FFD1D9");
        public static readonly Color Card = FromHex("#FFF9F0");
        public static readonly Color SoftPink = FromHex("#FFC7D0");
        public static readonly Color MainPink = FromHex("#FC6D77");
        public static readonly Color Accent = FromHex("#D94358");
        public static readonly Color DeepPink = FromHex("#A92A3E");
        public static readonly Color Button = FromHex("#FC6D77");
        public static readonly Color ButtonHover = FromHex("#E95264");
        public static readonly Color ButtonPressed = FromHex("#C93A4E");
        public static readonly Color LogoIvory = FromHex("#FDF7E5");
        public static readonly Color LogoOutline = FromHex("#671C19");
        public static readonly Color Ink = FromHex("#55252A");
        public static readonly Color Muted = FromHex("#76515A");
        public static readonly Color Disabled = FromHex("#D9A9B0");
        public static readonly Color Border = FromHex("#87302D");
        public static readonly Color Success = FromHex("#477454");
        public static readonly Color Failure = FromHex("#A92A3E");
        public static readonly Color Echo = FromHex("#F7A9BF");

        private static Font _font;
        private static Sprite _roundedSprite;
        private static Sprite _roundedBorderSprite;
        private static Sprite _circleSprite;
        private static Sprite _backgroundGradientSprite;
        private static Sprite _arrowSprite;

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

        public static Image AddTitleBackground(string name, Transform parent)
        {
            var image = AddPanel(name, parent, Color.white);
            image.sprite = BackgroundGradientSprite;
            image.type = Image.Type.Simple;
            return image;
        }

        public static Image AddRoundedBorder(string name, Transform parent, Color color)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = RoundedBorderSprite;
            image.type = Image.Type.Sliced;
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
            // Keep the graphic white so ColorTint applies the requested color exactly once.
            var panel = AddPanel(name, parent, Color.white, true, true);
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

        public static Text AddLogoText(
            string name,
            Transform parent,
            string value,
            int fontSize,
            TextAnchor alignment)
        {
            var text = AddText(name, parent, value, fontSize, alignment, LogoIvory, FontStyle.Bold);
            text.gameObject.AddComponent<CardPresentationTextOutline>().Configure(LogoOutline, 4f, 16);
            return text;
        }

        public static Image AddCircle(string name, Transform parent, Color color)
        {
            var image = AddPanel(name, parent, color);
            image.sprite = CircleSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return image;
        }

        public static Sprite ArrowSprite
        {
            get
            {
                if (_arrowSprite == null)
                {
                    _arrowSprite = CreateArrowSprite();
                }

                return _arrowSprite;
            }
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

        private static Sprite RoundedBorderSprite
        {
            get
            {
                if (_roundedBorderSprite == null)
                {
                    _roundedBorderSprite = CreateRoundedBorderSprite(64, 15, 3);
                }

                return _roundedBorderSprite;
            }
        }

        private static Sprite BackgroundGradientSprite
        {
            get
            {
                if (_backgroundGradientSprite == null)
                {
                    _backgroundGradientSprite = CreateBackgroundGradientSprite();
                }

                return _backgroundGradientSprite;
            }
        }

        private static Sprite CreateBackgroundGradientSprite()
        {
            const int width = 64;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Card Presentation Title Gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var top = FromHex("#FFB8C4");
            var middle = FromHex("#FFD1D9");
            var bottom = FromHex("#FFE6E8");
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                var vertical = y / (height - 1f);
                var baseColor = vertical < 0.5f
                    ? Color.Lerp(bottom, middle, vertical * 2f)
                    : Color.Lerp(middle, top, (vertical - 0.5f) * 2f);
                for (var x = 0; x < width; x++)
                {
                    var diagonal = (x / (width - 1f) + vertical) * 0.5f;
                    pixels[y * width + x] = Color.Lerp(baseColor, FromHex("#FFDADD"), diagonal * 0.16f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateArrowSprite()
        {
            const int width = 144;
            const int height = 96;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Card Presentation Logo Arrow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var inner = new[]
            {
                new Vector2(0.50f, 0.89f),
                new Vector2(0.16f, 0.52f),
                new Vector2(0.36f, 0.52f),
                new Vector2(0.36f, 0.12f),
                new Vector2(0.64f, 0.12f),
                new Vector2(0.64f, 0.52f),
                new Vector2(0.84f, 0.52f)
            };

            const int outlineRadius = 8;
            var innerMask = new bool[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var point = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                    innerMask[y * width + x] = PointInPolygon(point, inner);
                }
            }

            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var index = y * width + x;
                    if (innerMask[index])
                    {
                        pixels[index] = LogoIvory;
                        continue;
                    }

                    var outlined = false;
                    for (var offsetY = -outlineRadius; offsetY <= outlineRadius && !outlined; offsetY++)
                    {
                        var sampleY = y + offsetY;
                        if (sampleY < 0 || sampleY >= height)
                        {
                            continue;
                        }

                        for (var offsetX = -outlineRadius; offsetX <= outlineRadius; offsetX++)
                        {
                            if (offsetX * offsetX + offsetY * offsetY > outlineRadius * outlineRadius)
                            {
                                continue;
                            }

                            var sampleX = x + offsetX;
                            if (sampleX >= 0 && sampleX < width && innerMask[sampleY * width + sampleX])
                            {
                                outlined = true;
                                break;
                            }
                        }
                    }

                    pixels[index] = outlined ? LogoOutline : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] vertices)
        {
            var inside = false;
            for (int current = 0, previous = vertices.Length - 1; current < vertices.Length; previous = current++)
            {
                var a = vertices[current];
                var b = vertices[previous];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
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

        private static Sprite CreateRoundedBorderSprite(int size, int radius, int thickness)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Card Presentation Uniform Border",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var colors = new Color32[size * size];
            var innerSize = size - thickness * 2;
            var innerRadius = Mathf.Max(1, radius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var outerAlpha = RoundedRectAlpha(x, y, size, radius);
                    var insideInnerBounds = x >= thickness && x < size - thickness &&
                                            y >= thickness && y < size - thickness;
                    var innerAlpha = insideInnerBounds
                        ? RoundedRectAlpha(x - thickness, y - thickness, innerSize, innerRadius)
                        : 0f;
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(outerAlpha - innerAlpha) * 255f);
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
                new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
        }

        private static float RoundedRectAlpha(int x, int y, int size, int radius)
        {
            var dx = Mathf.Max(radius - x, x - (size - radius - 1), 0);
            var dy = Mathf.Max(radius - y, y - (size - radius - 1), 0);
            var distance = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(radius + 0.5f - distance);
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

    [DisallowMultipleComponent]
    internal sealed class CardPresentationTextOutline : BaseMeshEffect
    {
        [SerializeField] private Color effectColor = Color.black;
        [SerializeField, Min(0f)] private float thickness = 4f;
        [SerializeField, Range(8, 24)] private int sampleCount = 16;

        public void Configure(Color color, float size, int samples)
        {
            effectColor = color;
            thickness = Mathf.Max(0f, size);
            sampleCount = Mathf.Clamp(samples, 8, 24);
            graphic?.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertexHelper)
        {
            if (!IsActive() || thickness <= 0f || vertexHelper.currentVertCount == 0)
            {
                return;
            }

            var original = new List<UIVertex>();
            vertexHelper.GetUIVertexStream(original);
            if (original.Count == 0)
            {
                return;
            }

            var expanded = new List<UIVertex>(original.Count * (sampleCount + 1));
            for (var sample = 0; sample < sampleCount; sample++)
            {
                var angle = sample * Mathf.PI * 2f / sampleCount;
                var offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * thickness;
                for (var index = 0; index < original.Count; index++)
                {
                    var vertex = original[index];
                    vertex.position += offset;
                    var sourceAlpha = vertex.color.a / 255f;
                    vertex.color = new Color(effectColor.r, effectColor.g, effectColor.b, effectColor.a * sourceAlpha);
                    expanded.Add(vertex);
                }
            }

            expanded.AddRange(original);
            vertexHelper.Clear();
            vertexHelper.AddUIVertexTriangleStream(expanded);
        }
    }
}
