using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    internal static class WordSentenceClickUi
    {
        public static readonly Color Ink = new Color(1f, 0.97f, 0.98f, 1f);
        public static readonly Color Panel = Color.white;
        public static readonly Color Accent = new Color(0.9f, 0.2f, 0.43f, 1f);
        public static readonly Color Gold = new Color(0.79f, 0.09f, 0.33f, 1f);
        public static readonly Color Paper = new Color(0.22f, 0.2f, 0.22f, 1f);

        private static Font _font;
        private static Font _lightFont;
        private static Sprite _roundedSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;
        private static Sprite _softCircleSprite;
        private static Sprite _titleGradientSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGeneratedSpriteCache()
        {
            _roundedSprite = null;
            _pillSprite = null;
            _circleSprite = null;
            _softCircleSprite = null;
            _titleGradientSprite = null;
        }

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

        public static WordSentenceClickSpeechBubble AddSpeechBubble(string name, Transform parent, Color color, bool tailOnRight)
        {
            var rect = AddRect(name, parent);
            if (rect.gameObject.GetComponent<CanvasRenderer>() == null)
            {
                rect.gameObject.AddComponent<CanvasRenderer>();
            }

            var bubble = rect.gameObject.AddComponent<WordSentenceClickSpeechBubble>();
            bubble.color = color;
            bubble.raycastTarget = false;
            bubble.TailOnRight = tailOnRight;
            return bubble;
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

        public static void AddPressFeedback(RectTransform rect)
        {
            if (rect != null && rect.GetComponent<WordSentenceClickPressFeedback>() == null)
            {
                rect.gameObject.AddComponent<WordSentenceClickPressFeedback>();
            }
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

        public static bool TryGetPrimaryRelease(out Vector2 screenPosition)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }

            if (Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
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
                if (!IsSpriteUsable(_roundedSprite))
                {
                    _roundedSprite = CreateRoundedSprite(256, 256, 70, 62);
                }

                return _roundedSprite;
            }
        }

        private static Sprite PillSprite
        {
            get
            {
                if (!IsSpriteUsable(_pillSprite))
                {
                    _pillSprite = CreateRoundedSprite(512, 128, 58, 54);
                }

                return _pillSprite;
            }
        }

        private static Sprite CircleSprite
        {
            get
            {
                if (!IsSpriteUsable(_circleSprite))
                {
                    _circleSprite = CreateCircleSprite(192, false);
                }

                return _circleSprite;
            }
        }

        private static Sprite SoftCircleSprite
        {
            get
            {
                if (!IsSpriteUsable(_softCircleSprite))
                {
                    _softCircleSprite = CreateCircleSprite(256, true);
                }

                return _softCircleSprite;
            }
        }

        private static Sprite TitleGradientSprite
        {
            get
            {
                if (!IsSpriteUsable(_titleGradientSprite))
                {
                    _titleGradientSprite = CreateTitleGradientSprite();
                }

                return _titleGradientSprite;
            }
        }

        private static bool IsSpriteUsable(Sprite sprite)
        {
            return sprite != null && sprite.texture != null;
        }

        private static Sprite CreateRoundedSprite(int width, int height, int radius, int border)
        {
            var safeRadius = Mathf.Clamp(radius, 1, (Mathf.Min(width, height) - 2) / 2);
            var safeBorder = Mathf.Clamp(border, 1, safeRadius);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[width * height];
            var clear = new Color(1f, 1f, 1f, 0f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var nearestX = Mathf.Clamp(x, safeRadius, width - safeRadius - 1);
                    var nearestY = Mathf.Clamp(y, safeRadius, height - safeRadius - 1);
                    var dx = x - nearestX;
                    var dy = y - nearestY;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = Mathf.Clamp01(safeRadius + 0.5f - distance);
                    pixels[y * width + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(safeBorder, safeBorder, safeBorder, safeBorder));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateCircleSprite(int size, bool soft)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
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
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateTitleGradientSprite()
        {
            const int width = 1024;
            const int height = 1024;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[width * height];
            var top = new Color(1f, 0.72f, 0.77f, 1f);
            var middle = new Color(1f, 0.82f, 0.85f, 1f);
            var bottom = new Color(1f, 0.9f, 0.91f, 1f);

            for (var y = 0; y < height; y++)
            {
                var vertical = (float)y / (height - 1);
                var baseColor = vertical < 0.55f
                    ? Color.Lerp(bottom, middle, vertical / 0.55f)
                    : Color.Lerp(middle, top, (vertical - 0.55f) / 0.45f);

                for (var x = 0; x < width; x++)
                {
                    var horizontal = (float)x / (width - 1);
                    var diagonal = Mathf.Clamp01((horizontal * 0.65f) + (vertical * 0.35f));
                    var glow = Mathf.Sin((horizontal * 1.7f + vertical * 1.25f) * Mathf.PI) * 0.008f;
                    var color = Color.Lerp(baseColor, new Color(1f, 0.86f, 0.88f, 1f), diagonal * 0.18f);
                    pixels[y * width + x] = new Color(
                        Mathf.Clamp01(color.r + glow),
                        Mathf.Clamp01(color.g + glow),
                        Mathf.Clamp01(color.b + glow),
                        1f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WordSentenceClickSpeechBubble : MaskableGraphic
    {
        [SerializeField] private bool _tailOnRight;

        public bool TailOnRight
        {
            get => _tailOnRight;
            set
            {
                if (_tailOnRight == value)
                {
                    return;
                }

                _tailOnRight = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            var radius = Mathf.Min(28f, rect.height * 0.46f, rect.width * 0.22f);
            radius = Mathf.Max(4f, radius);
            var tailWidth = Mathf.Min(34f, rect.width * 0.22f);
            var tailHalfHeight = Mathf.Min(17f, rect.height * 0.28f);
            var tailCenterY = rect.yMax - Mathf.Min(28f, rect.height * 0.44f);
            var tailTop = Mathf.Clamp(tailCenterY + tailHalfHeight, rect.yMin + radius * 0.3f, rect.yMax - radius * 0.15f);
            var tailBottom = Mathf.Clamp(tailCenterY - tailHalfHeight, rect.yMin + radius * 0.15f, rect.yMax - radius * 0.3f);
            if (tailBottom > tailTop)
            {
                var swap = tailBottom;
                tailBottom = tailTop;
                tailTop = swap;
            }

            var points = new List<Vector2>(48);
            BuildPerimeter(points, rect, radius, tailWidth, tailTop, tailBottom, _tailOnRight);
            if (points.Count < 3)
            {
                return;
            }

            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = rect.center;
            vh.AddVert(vertex);

            for (var i = 0; i < points.Count; i++)
            {
                vertex.position = points[i];
                vh.AddVert(vertex);
            }

            for (var i = 0; i < points.Count; i++)
            {
                var current = i + 1;
                var next = i == points.Count - 1 ? 1 : i + 2;
                vh.AddTriangle(0, current, next);
            }
        }

        private static void BuildPerimeter(
            List<Vector2> points,
            Rect rect,
            float radius,
            float tailWidth,
            float tailTop,
            float tailBottom,
            bool tailOnRight)
        {
            points.Add(new Vector2(rect.xMin + radius, rect.yMax));
            points.Add(new Vector2(rect.xMax - radius, rect.yMax));
            AddArc(points, new Vector2(rect.xMax - radius, rect.yMax - radius), radius, 90f, 0f);

            if (tailOnRight)
            {
                points.Add(new Vector2(rect.xMax, tailTop));
                points.Add(new Vector2(rect.xMax + tailWidth, tailTop));
                points.Add(new Vector2(rect.xMax, tailBottom));
            }

            points.Add(new Vector2(rect.xMax, rect.yMin + radius));
            AddArc(points, new Vector2(rect.xMax - radius, rect.yMin + radius), radius, 0f, -90f);
            points.Add(new Vector2(rect.xMin + radius, rect.yMin));
            AddArc(points, new Vector2(rect.xMin + radius, rect.yMin + radius), radius, -90f, -180f);

            if (!tailOnRight)
            {
                points.Add(new Vector2(rect.xMin, tailBottom));
                points.Add(new Vector2(rect.xMin - tailWidth, tailTop));
                points.Add(new Vector2(rect.xMin, tailTop));
            }

            points.Add(new Vector2(rect.xMin, rect.yMax - radius));
            AddArc(points, new Vector2(rect.xMin + radius, rect.yMax - radius), radius, 180f, 90f);
        }

        private static void AddArc(List<Vector2> points, Vector2 center, float radius, float startDegrees, float endDegrees)
        {
            const int Segments = 8;
            for (var i = 1; i <= Segments; i++)
            {
                var t = (float)i / Segments;
                var angle = Mathf.Lerp(startDegrees, endDegrees, t) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class WordSentenceClickPressFeedback :
        MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        private RectTransform _rect;
        private Image _image;
        private Vector2 _basePosition;
        private Vector3 _baseScale;
        private Color _baseColor;
        private float _clickPulseRemaining;
        private bool _pressed;
        private bool _hasBaseTransform;
        private const float PressedScale = 0.955f;
        private const float PressedOffsetY = -6f;
        private const float ClickPulseDuration = 0.16f;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _image = GetComponent<Image>();
            CaptureBaseTransform();
        }

        private void OnEnable()
        {
            _pressed = false;
            _clickPulseRemaining = 0f;
            CaptureBaseTransform();
            ResetVisualState();
        }

        private void OnDisable()
        {
            _pressed = false;
            _clickPulseRemaining = 0f;
            ResetVisualState();
        }

        private void Update()
        {
            if (_rect == null)
            {
                return;
            }

            CaptureBaseTransform();
            if (_clickPulseRemaining > 0f)
            {
                _clickPulseRemaining = Mathf.Max(0f, _clickPulseRemaining - Time.unscaledDeltaTime);
            }

            var pulse = _clickPulseRemaining > 0f
                ? Mathf.Sin((_clickPulseRemaining / ClickPulseDuration) * Mathf.PI) * 0.018f
                : 0f;
            ApplyVisualState(_pressed, pulse);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            CaptureBaseTransform();
            _pressed = true;
            _clickPulseRemaining = 0f;
            ApplyVisualState(true, 0f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            ApplyVisualState(false, 0f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
            ApplyVisualState(false, 0f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _clickPulseRemaining = ClickPulseDuration;
        }

        private void CaptureBaseTransform()
        {
            if (_hasBaseTransform)
            {
                return;
            }

            if (_rect == null)
            {
                _rect = GetComponent<RectTransform>();
            }

            if (_image == null)
            {
                _image = GetComponent<Image>();
            }

            if (_rect == null)
            {
                return;
            }

            _basePosition = _rect.anchoredPosition;
            _baseScale = _rect.localScale;
            _baseColor = _image != null ? _image.color : Color.white;
            _hasBaseTransform = true;
        }

        private void ResetVisualState()
        {
            if (!_hasBaseTransform || _rect == null)
            {
                return;
            }

            _rect.anchoredPosition = _basePosition;
            _rect.localScale = _baseScale;
            if (_image != null)
            {
                _image.color = _baseColor;
            }
        }

        private void ApplyVisualState(bool pressed, float pulse)
        {
            if (!_hasBaseTransform || _rect == null)
            {
                return;
            }

            _rect.localScale = _baseScale * (pressed ? PressedScale : 1f + pulse);
            _rect.anchoredPosition = _basePosition + new Vector2(0f, pressed ? PressedOffsetY : 0f);
            if (_image != null)
            {
                _image.color = pressed ? ScaleColor(_baseColor, 0.88f) : _baseColor;
            }
        }

        private static Color ScaleColor(Color color, float scale)
        {
            return new Color(color.r * scale, color.g * scale, color.b * scale, color.a);
        }
    }
}
