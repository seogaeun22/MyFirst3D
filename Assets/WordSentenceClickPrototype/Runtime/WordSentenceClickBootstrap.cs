using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Prototype Bootstrap")]
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class WordSentenceClickBootstrap : MonoBehaviour
    {
        private const string RootName = "[Word Sentence Click Prototype]";

        private RectTransform _root;
        private GameObject _startPanel;
        private RectTransform _startButton;
        private Text _lastResultText;
        private WordSentenceClickConfig _config;
        private WordSentenceClickGame _game;
        private string _lastResult = "None";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindFirstObjectByType<WordSentenceClickBootstrap>() != null)
            {
                return;
            }

            var gameObject = new GameObject(
                RootName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(WordSentenceClickBootstrap));

            DontDestroyOnLoad(gameObject);
        }

        private void Awake()
        {
            _root = GetComponent<RectTransform>();
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _config = WordSentenceClickConfigLoader.Load();
            BuildStartScreen();
            ShowStartScreen();
        }

        private void Update()
        {
            if (_game == null)
            {
                if (WasStartPressed() || WasStartClicked())
                {
                    StartWordGame();
                }

                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseGame("Closed");
            }
        }

        private void BuildStartScreen()
        {
            _startPanel = WordSentenceClickUi.AddPanel("Start Panel", _root, new Color(0.06f, 0.07f, 0.1f, 0.94f)).gameObject;
            var startRect = _startPanel.GetComponent<RectTransform>();
            WordSentenceClickUi.Stretch(startRect, 0f, 0f, 0f, 0f);

            var title = WordSentenceClickUi.AddText(
                "Title",
                startRect,
                "Prototype Start",
                46,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(900f, 90f), new Vector2(0f, 210f));

            var subtitle = WordSentenceClickUi.AddText(
                "Subtitle",
                startRect,
                "Press 1 to open the moving word sentence mini game.",
                28,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.86f, 0.9f, 1f));
            WordSentenceClickUi.Center(subtitle.rectTransform, new Vector2(980f, 64f), new Vector2(0f, 142f));

            var buttonImage = WordSentenceClickUi.AddPanel("Start Word Game Button", startRect, WordSentenceClickUi.Accent);
            _startButton = buttonImage.rectTransform;
            WordSentenceClickUi.Center(_startButton, new Vector2(640f, 96f), new Vector2(0f, 20f));

            var buttonText = WordSentenceClickUi.AddText(
                "Button Text",
                _startButton,
                "1  Word Sentence Click",
                32,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(buttonText.rectTransform, 12f, 12f, 8f, 8f);

            _lastResultText = WordSentenceClickUi.AddText(
                "Last Result",
                startRect,
                string.Empty,
                20,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Gold);
            WordSentenceClickUi.Center(_lastResultText.rectTransform, new Vector2(800f, 42f), new Vector2(0f, -74f));

            var editHint = WordSentenceClickUi.AddText(
                "Edit Hint",
                startRect,
                "Edit words in Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/WordSentenceClickConfig.json",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.74f, 0.76f, 0.8f, 1f));
            WordSentenceClickUi.Center(editHint.rectTransform, new Vector2(1320f, 48f), new Vector2(0f, -190f));
        }

        private void ShowStartScreen()
        {
            if (_startPanel != null)
            {
                _startPanel.SetActive(true);
            }

            if (_lastResultText != null)
            {
                _lastResultText.text = "Last result: " + _lastResult;
            }
        }

        private void StartWordGame()
        {
            if (_game != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Word Sentence Click Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _game = gameRoot.AddComponent<WordSentenceClickGame>();
            _game.Configure(_config.GetRound(0));
            _game.Completed += HandleGameCompleted;
            _game.Begin();
        }

        private void HandleGameCompleted(string resultKey)
        {
            CloseGame(resultKey);
        }

        private void CloseGame(string resultKey)
        {
            _lastResult = resultKey;

            if (_game != null)
            {
                _game.Completed -= HandleGameCompleted;
                Destroy(_game.gameObject);
                _game = null;
            }

            ShowStartScreen();
        }

        private bool WasStartPressed()
        {
            if (Keyboard.current == null)
            {
                return false;
            }

            return Keyboard.current.digit1Key.wasPressedThisFrame ||
                   Keyboard.current.numpad1Key.wasPressedThisFrame;
        }

        private bool WasStartClicked()
        {
            return _startButton != null &&
                   WordSentenceClickUi.TryGetPrimaryClick(out var clickPosition) &&
                   RectTransformUtility.RectangleContainsScreenPoint(_startButton, clickPosition, null);
        }
    }
}
