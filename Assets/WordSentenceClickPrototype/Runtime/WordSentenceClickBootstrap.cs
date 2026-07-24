using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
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
        private RectTransform _wordButton;
        private RectTransform _thoughtButton;
        private RectTransform _loveShoutButton;
        private Text _lastResultText;
        private WordSentenceClickConfig _wordConfig;
        private ThoughtTypingConfig _thoughtConfig;
        private WordSentenceClickGame _wordGame;
        private ThoughtTypingGame _thoughtGame;
        private LoveShoutGame _loveShoutGame;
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
            EnsureEventSystem();

            _root = GetComponent<RectTransform>();
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _wordConfig = WordSentenceClickConfigLoader.Load();
            _thoughtConfig = ThoughtTypingConfigLoader.Load();
            BuildStartScreen();
            ShowStartScreen();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystem = new GameObject(
                "[Word Sentence Click EventSystem]",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        private void Update()
        {
            if (_wordGame == null && _thoughtGame == null && _loveShoutGame == null)
            {
                if (WasNumberPressed(1) || WasClicked(_wordButton))
                {
                    StartWordGame();
                    return;
                }

                if (WasNumberPressed(2) || WasClicked(_thoughtButton))
                {
                    StartThoughtGame();
                    return;
                }

                if (WasNumberPressed(3) || WasClicked(_loveShoutButton))
                {
                    StartLoveShoutGame();
                    return;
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
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(900f, 90f), new Vector2(0f, 230f));

            var subtitle = WordSentenceClickUi.AddText(
                "Subtitle",
                startRect,
                "Press 1 for word search. Press 2 for thought typing. Press 3 for love shout.",
                28,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.86f, 0.9f, 1f));
            WordSentenceClickUi.Center(subtitle.rectTransform, new Vector2(1120f, 64f), new Vector2(0f, 160f));

            _wordButton = CreateStartButton(
                startRect,
                "Start Word Game Button",
                "1  Word Sentence Click",
                new Vector2(-360f, 68f),
                WordSentenceClickUi.Accent);

            _thoughtButton = CreateStartButton(
                startRect,
                "Start Thought Game Button",
                "2  Thought Typing",
                new Vector2(360f, 68f),
                new Color(0.24f, 0.45f, 0.94f, 1f));

            _loveShoutButton = CreateStartButton(
                startRect,
                "Start Love Shout Button",
                "3  Love Shout",
                new Vector2(0f, -58f),
                new Color(0.95f, 0.23f, 0.48f, 1f));

            _lastResultText = WordSentenceClickUi.AddText(
                "Last Result",
                startRect,
                string.Empty,
                20,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Gold);
            WordSentenceClickUi.Center(_lastResultText.rectTransform, new Vector2(900f, 42f), new Vector2(0f, -96f));

            var editHint = WordSentenceClickUi.AddText(
                "Edit Hint",
                startRect,
                "Edit data in Assets/WordSentenceClickPrototype/Resources",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.74f, 0.76f, 0.8f, 1f));
            WordSentenceClickUi.Center(editHint.rectTransform, new Vector2(1420f, 48f), new Vector2(0f, -200f));
        }

        private RectTransform CreateStartButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 offset,
            Color color)
        {
            var buttonImage = WordSentenceClickUi.AddPanel(name, parent, color);
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(620f, 96f), offset);

            var buttonText = WordSentenceClickUi.AddText(
                name + " Text",
                button,
                label,
                30,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(buttonText.rectTransform, 12f, 12f, 8f, 8f);
            return button;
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
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Word Sentence Click Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _wordGame = gameRoot.AddComponent<WordSentenceClickGame>();
            _wordGame.Configure(_wordConfig.GetRound(0));
            _wordGame.Completed += HandleGameCompleted;
            _wordGame.Begin();
        }

        private void StartThoughtGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Thought Typing Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _thoughtGame = gameRoot.AddComponent<ThoughtTypingGame>();
            _thoughtGame.Configure(_thoughtConfig.GetRound(0));
            _thoughtGame.Completed += HandleGameCompleted;
            _thoughtGame.Begin();
        }

        private void StartLoveShoutGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Love Shout Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _loveShoutGame = gameRoot.AddComponent<LoveShoutGame>();
            _loveShoutGame.Completed += HandleGameCompleted;
            _loveShoutGame.Begin();
        }

        private void HandleGameCompleted(string resultKey)
        {
            CloseGame(resultKey);
        }

        private void CloseGame(string resultKey)
        {
            _lastResult = resultKey;

            if (_wordGame != null)
            {
                _wordGame.Completed -= HandleGameCompleted;
                Destroy(_wordGame.gameObject);
                _wordGame = null;
            }

            if (_thoughtGame != null)
            {
                _thoughtGame.Completed -= HandleGameCompleted;
                Destroy(_thoughtGame.gameObject);
                _thoughtGame = null;
            }

            if (_loveShoutGame != null)
            {
                _loveShoutGame.Completed -= HandleGameCompleted;
                Destroy(_loveShoutGame.gameObject);
                _loveShoutGame = null;
            }

            ShowStartScreen();
        }

        private bool WasNumberPressed(int number)
        {
            if (Keyboard.current == null)
            {
                return false;
            }

            return number switch
            {
                1 => Keyboard.current.digit1Key.wasPressedThisFrame ||
                     Keyboard.current.numpad1Key.wasPressedThisFrame,
                2 => Keyboard.current.digit2Key.wasPressedThisFrame ||
                     Keyboard.current.numpad2Key.wasPressedThisFrame,
                3 => Keyboard.current.digit3Key.wasPressedThisFrame ||
                     Keyboard.current.numpad3Key.wasPressedThisFrame,
                _ => false
            };
        }

        private static bool WasClicked(RectTransform button)
        {
            return button != null &&
                   WordSentenceClickUi.TryGetPrimaryClick(out var clickPosition) &&
                   RectTransformUtility.RectangleContainsScreenPoint(button, clickPosition, null);
        }
    }
}
