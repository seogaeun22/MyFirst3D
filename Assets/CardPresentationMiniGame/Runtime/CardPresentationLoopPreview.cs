using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.CardPresentation
{
    [RequireComponent(typeof(RectTransform))]
    internal sealed class CardPresentationLoopPreview : MonoBehaviour
    {
        private const float LoopSeconds = 2.4f;

        private RawImage _frameA;
        private RawImage _frameB;
        private RectTransform _artRoot;
        private float _startedAt;

        public void Configure(int sceneIndex)
        {
            ClearChildren();

            var background = CardPresentationMiniGameUi.AddPanel(
                "Pixel Gameplay Mask",
                transform,
                CardPresentationMiniGameUi.SoftPink,
                true);
            CardPresentationMiniGameUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);
            background.gameObject.AddComponent<RectMask2D>();

            _artRoot = CardPresentationMiniGameUi.AddRect("Animated Pixel Gameplay", background.transform);
            CardPresentationMiniGameUi.Stretch(_artRoot, -4f, -4f, -4f, -4f);

            var textureA = Resources.Load<Texture2D>("PixelCards/video-strip-a");
            var textureB = Resources.Load<Texture2D>("PixelCards/video-strip-b");
            _frameA = CardPresentationMiniGameUi.AddPixelStripImage("Gameplay Frame A", _artRoot, textureA, sceneIndex);
            _frameB = CardPresentationMiniGameUi.AddPixelStripImage("Gameplay Frame B", _artRoot, textureB, sceneIndex);
            CardPresentationMiniGameUi.Stretch(_frameA.rectTransform, 0f, 0f, 0f, 0f);
            CardPresentationMiniGameUi.Stretch(_frameB.rectTransform, 0f, 0f, 0f, 0f);

            _frameA.color = Color.white;
            _frameB.color = new Color(1f, 1f, 1f, 0f);
            _startedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (_frameA == null || _frameB == null || _artRoot == null)
            {
                return;
            }

            var phase = Mathf.Repeat(Time.unscaledTime - _startedAt, LoopSeconds) / LoopSeconds;
            var frameBAlpha = phase < 0.42f
                ? SmoothStep(0.30f, 0.42f, phase)
                : phase < 0.78f
                    ? 1f
                    : 1f - SmoothStep(0.78f, 0.92f, phase);

            _frameA.color = new Color(1f, 1f, 1f, 1f - frameBAlpha);
            _frameB.color = new Color(1f, 1f, 1f, frameBAlpha);

            var cameraBreath = Mathf.Sin(phase * Mathf.PI * 2f);
            _artRoot.localScale = Vector3.one * (1.015f + cameraBreath * 0.006f);
            _artRoot.anchoredPosition = new Vector2(cameraBreath * 1.5f, 0f);
        }

        private static float SmoothStep(float start, float end, float value)
        {
            var t = Mathf.Clamp01((value - start) / Mathf.Max(0.0001f, end - start));
            return t * t * (3f - 2f * t);
        }

        private void ClearChildren()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }
    }
}
