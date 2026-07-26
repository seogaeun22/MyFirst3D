using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    internal static class MiniGamePhraseUi
    {
        private const string ResourceFolder = "WordSentenceClickPrototype/MiniGamePhrases/";
        private const string StartResource = ResourceFolder + "MiniGameStart";
        private const string SuccessResource = ResourceFolder + "MiniGameSuccess";
        private const string FailureResource = ResourceFolder + "MiniGameFailure";

        private static Sprite _startSprite;
        private static Sprite _successSprite;
        private static Sprite _failureSprite;

        public static Sprite StartSprite => Load(ref _startSprite, StartResource);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _startSprite = null;
            _successSprite = null;
            _failureSprite = null;
        }

        public static Image AddStartPhrase(Transform parent)
        {
            return AddPhraseImage(
                "Mini Game Start Phrase",
                parent,
                StartSprite,
                new Vector2(0.05f, 0.15f),
                new Vector2(0.95f, 0.85f));
        }

        public static GameObject AddResultOverlay(Transform parent, out Image phraseImage)
        {
            var overlay = WordSentenceClickUi.AddPanel(
                "Mini Game Result Overlay",
                parent,
                new Color(0.08f, 0.035f, 0.065f, 0.48f));
            WordSentenceClickUi.Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);
            overlay.raycastTarget = true;

            phraseImage = AddPhraseImage(
                "Mini Game Result Phrase",
                overlay.transform,
                null,
                new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.92f));

            return overlay.gameObject;
        }

        public static void SetResult(Image phraseImage, bool success)
        {
            if (phraseImage == null)
            {
                return;
            }

            phraseImage.sprite = success
                ? Load(ref _successSprite, SuccessResource)
                : Load(ref _failureSprite, FailureResource);
            phraseImage.enabled = phraseImage.sprite != null;
        }

        private static Image AddPhraseImage(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        private static Sprite Load(ref Sprite cache, string resourcePath)
        {
            if (cache != null)
            {
                return cache;
            }

            cache = Resources.Load<Sprite>(resourcePath);
            if (cache == null)
            {
                Debug.LogError($"Mini game phrase image could not be loaded from Resources/{resourcePath}.");
            }

            return cache;
        }
    }
}
