using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Darkness Spotlight")]
    public sealed class WordSentenceClickSpotlight : MonoBehaviour
    {
        private const int DarknessTextureSize = 512;
        private const int GlowTextureSize = 128;

        private readonly Color32[] _darknessPixels = new Color32[DarknessTextureSize * DarknessTextureSize];

        private RectTransform _rectTransform;
        private RawImage _darknessImage;
        private RawImage _glowImage;
        private Texture2D _darknessTexture;
        private Texture2D _glowTexture;
        private Vector2 _revealLocalPosition;
        private Vector2 _lastRenderedPosition = new Vector2(float.NaN, float.NaN);
        private Vector2 _lastRenderedSize = new Vector2(float.NaN, float.NaN);
        private float _darknessAlpha = 1f;
        private float _radius = 145f;
        private float _softness = 95f;
        private bool _revealActive;
        private bool _lastRenderedActive;
        private bool _raycastTarget;

        public bool raycastTarget
        {
            get => _raycastTarget;
            set
            {
                _raycastTarget = value;
                if (_darknessImage != null)
                {
                    _darknessImage.raycastTarget = value;
                }

                if (_glowImage != null)
                {
                    _glowImage.raycastTarget = value;
                }
            }
        }

        public void Configure(float darknessAlpha, float radius, float softness)
        {
            _darknessAlpha = Mathf.Clamp01(darknessAlpha);
            _radius = Mathf.Max(1f, radius);
            _softness = Mathf.Max(0f, softness);
            EnsureGraphics();
            RenderDarkness(true);
            UpdateGlow();
        }

        public void SetReveal(Vector2 localPosition, bool active)
        {
            _revealLocalPosition = localPosition;
            _revealActive = active;
            EnsureGraphics();
            RenderDarkness(false);
            UpdateGlow();
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            EnsureGraphics();
            RenderDarkness(true);
            UpdateGlow();
        }

        private void OnDestroy()
        {
            if (_darknessTexture != null)
            {
                Destroy(_darknessTexture);
            }

            if (_glowTexture != null)
            {
                Destroy(_glowTexture);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            RenderDarkness(true);
            UpdateGlow();
        }

        private void EnsureGraphics()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_darknessTexture == null)
            {
                _darknessTexture = new Texture2D(DarknessTextureSize, DarknessTextureSize, TextureFormat.RGBA32, false);
                _darknessTexture.wrapMode = TextureWrapMode.Clamp;
                _darknessTexture.filterMode = FilterMode.Bilinear;
            }

            if (_darknessImage == null)
            {
                _darknessImage = gameObject.GetComponent<RawImage>();
                if (_darknessImage == null)
                {
                    _darknessImage = gameObject.AddComponent<RawImage>();
                }

                _darknessImage.texture = _darknessTexture;
                _darknessImage.color = Color.white;
                _darknessImage.raycastTarget = _raycastTarget;
            }

            if (_glowTexture == null)
            {
                _glowTexture = CreateGlowTexture();
            }

            if (_glowImage == null)
            {
                var glowRect = WordSentenceClickUi.AddRect("Mouse Light Glow", transform);
                _glowImage = glowRect.gameObject.AddComponent<RawImage>();
                _glowImage.texture = _glowTexture;
                _glowImage.color = Color.white;
                _glowImage.raycastTarget = _raycastTarget;
            }
        }

        private void RenderDarkness(bool force)
        {
            if (_darknessTexture == null || _rectTransform == null)
            {
                return;
            }

            var rect = _rectTransform.rect;
            var size = rect.size;
            if (size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            if (!force &&
                _lastRenderedActive == _revealActive &&
                Vector2.SqrMagnitude(_lastRenderedPosition - _revealLocalPosition) < 1f &&
                Vector2.SqrMagnitude(_lastRenderedSize - size) < 1f)
            {
                return;
            }

            _lastRenderedActive = _revealActive;
            _lastRenderedPosition = _revealLocalPosition;
            _lastRenderedSize = size;

            var fullAlpha = (byte)Mathf.RoundToInt(_darknessAlpha * 255f);
            if (!_revealActive)
            {
                FillTexture(fullAlpha);
                return;
            }

            var radius = Mathf.Max(1f, _radius);
            var softEdge = Mathf.Max(0.0001f, _softness);

            for (var y = 0; y < DarknessTextureSize; y++)
            {
                var normalizedY = (y + 0.5f) / DarknessTextureSize;
                var localY = Mathf.Lerp(rect.yMin, rect.yMax, normalizedY);
                for (var x = 0; x < DarknessTextureSize; x++)
                {
                    var normalizedX = (x + 0.5f) / DarknessTextureSize;
                    var localX = Mathf.Lerp(rect.xMin, rect.xMax, normalizedX);
                    var distance = Vector2.Distance(new Vector2(localX, localY), _revealLocalPosition);
                    var alpha = fullAlpha;

                    if (distance <= radius)
                    {
                        alpha = 0;
                    }
                    else if (distance < radius + softEdge)
                    {
                        var t = Mathf.InverseLerp(radius, radius + softEdge, distance);
                        t = t * t * (3f - 2f * t);
                        alpha = (byte)Mathf.RoundToInt(fullAlpha * t);
                    }

                    _darknessPixels[y * DarknessTextureSize + x] = new Color32(0, 0, 0, (byte)alpha);
                }
            }

            _darknessTexture.SetPixels32(_darknessPixels);
            _darknessTexture.Apply(false);
        }

        private void FillTexture(byte alpha)
        {
            var color = new Color32(0, 0, 0, alpha);
            for (var i = 0; i < _darknessPixels.Length; i++)
            {
                _darknessPixels[i] = color;
            }

            _darknessTexture.SetPixels32(_darknessPixels);
            _darknessTexture.Apply(false);
        }

        private void UpdateGlow()
        {
            if (_glowImage == null)
            {
                return;
            }

            _glowImage.gameObject.SetActive(_revealActive);
            if (!_revealActive)
            {
                return;
            }

            var rect = _glowImage.rectTransform;
            var glowSize = (_radius + _softness) * 2f;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(glowSize, glowSize);
            rect.anchoredPosition = _revealLocalPosition;
            rect.SetAsLastSibling();
        }

        private static Texture2D CreateGlowTexture()
        {
            var texture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[GlowTextureSize * GlowTextureSize];
            var center = (GlowTextureSize - 1) * 0.5f;
            var maxDistance = Mathf.Max(1f, center);

            for (var y = 0; y < GlowTextureSize; y++)
            {
                for (var x = 0; x < GlowTextureSize; x++)
                {
                    var dx = (x - center) / maxDistance;
                    var dy = (y - center) / maxDistance;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var t = Mathf.Clamp01(1f - distance);
                    t = t * t * (3f - 2f * t);
                    var alpha = (byte)Mathf.RoundToInt(42f * t);
                    pixels[y * GlowTextureSize + x] = new Color32(255, 244, 194, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }
    }
}
