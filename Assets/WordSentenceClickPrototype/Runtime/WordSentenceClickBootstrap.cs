using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using MyFirst3D.CardPresentation;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Prototype Bootstrap")]
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class WordSentenceClickBootstrap : MonoBehaviour
    {
        private const string RootName = "[Word Sentence Click Prototype]";
        private const string GaeunScenarioMemoryResourcePath = "WordSentenceClickPrototype/GaeunScenarioMemory";

        private RectTransform _root;
        private GameObject _startPanel;
        private RectTransform _titleMenuPanel;
        private RectTransform _titleStartButton;
        private RectTransform _titleFlowchartButton;
        private RectTransform _titleConfigButton;
        private RectTransform _titleExitButton;
        private WordSentenceClickConfig _wordConfig;
        private ThoughtTypingConfig _thoughtConfig;
        private WordSentenceClickGame _wordGame;
        private ThoughtTypingGame _thoughtGame;
        private LoveShoutGame _loveShoutGame;
        private MomoTalkChatGame _momoTalkGame;
        private CardPresentationMiniGame _cardPresentationGame;
        private VisualNovelRouteGame _routeGame;
        private bool _routeSuspendedByMiniGame;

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
            canvas.pixelPerfect = true;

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
            if (_wordGame == null && _thoughtGame == null && _loveShoutGame == null && _momoTalkGame == null && _cardPresentationGame == null && _routeGame == null)
            {
                if (WasNumberPressed(1))
                {
                    StartWordGame();
                    return;
                }

                if (WasNumberPressed(2))
                {
                    StartThoughtGame();
                    return;
                }

                if (WasNumberPressed(3))
                {
                    StartLoveShoutGame();
                    return;
                }

                if (WasNumberPressed(4))
                {
                    StartMomoTalkGame();
                    return;
                }

                if (WasNumberPressed(5))
                {
                    StartMomoTalkGame(true);
                    return;
                }

                if (WasNumberPressed(6))
                {
                    StartFavoriteGameQuestionGame();
                    return;
                }

                if (WasNumberPressed(7))
                {
                    StartPresentationGame();
                    return;
                }

                if (WasConfirmPressed() || WasClicked(_titleStartButton))
                {
                    StartVisualNovelRoute(VisualNovelRouteGame.StartSceneId, false);
                    return;
                }

                if (WasClicked(_titleFlowchartButton))
                {
                    StartVisualNovelRoute(null, true);
                    return;
                }

                if (WasClicked(_titleConfigButton))
                {
                    SetTitleMessage(string.Empty);
                    return;
                }

                if (WasClicked(_titleExitButton))
                {
                    ExitGame();
                    return;
                }

                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_routeGame != null &&
                    !_routeSuspendedByMiniGame &&
                    _wordGame == null &&
                    _thoughtGame == null &&
                    _loveShoutGame == null &&
                    _momoTalkGame == null &&
                    _cardPresentationGame == null)
                {
                    return;
                }

                CloseGame("Closed");
            }
        }

        private void BuildStartScreen()
        {
            _startPanel = WordSentenceClickUi.AddTitleGradient("Title Panel", _root).gameObject;
            var startRect = _startPanel.GetComponent<RectTransform>();
            WordSentenceClickUi.Stretch(startRect, 0f, 0f, 0f, 0f);

            AddTitleDecorations(startRect);
            AddTitleLogo(startRect);

            BuildTitleMenu(startRect);

            var testHint = WordSentenceClickUi.AddText(
                "Mini Game Keyboard Hint",
                startRect,
                "\uc22b\uc790\ud0a4 1-7  \u00b7  \ubbf8\ub2c8\uac8c\uc784 \ud14c\uc2a4\ud2b8",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.55f, 0.31f, 0.35f, 0.72f));
            WordSentenceClickUi.UseLightFont(testHint);
            testHint.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(testHint.rectTransform, new Vector2(520f, 34f), new Vector2(0f, -454f));
        }

        private static void AddTitleLogo(RectTransform parent)
        {
            var logoTexture = Resources.Load<Texture2D>("WordSentenceClickPrototype/TitleLogo");
            if (logoTexture == null)
            {
                Debug.LogError("Title logo resource could not be loaded.");
                return;
            }

            var logoSprite = Sprite.Create(
                logoTexture,
                new Rect(0f, 0f, logoTexture.width, logoTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            var logo = WordSentenceClickUi.AddPanel("Title Logo", parent, Color.white);
            logo.sprite = logoSprite;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            WordSentenceClickUi.Center(logo.rectTransform, new Vector2(1300f, 650f), new Vector2(0f, 242f));
        }

        private static void AddTitleDecorations(RectTransform parent)
        {
            var topGlow = WordSentenceClickUi.AddCircle(
                "Top Soft Circle",
                parent,
                new Color(1f, 0.52f, 0.62f, 0.13f),
                true);
            topGlow.raycastTarget = false;
            WordSentenceClickUi.Center(topGlow.rectTransform, new Vector2(520f, 520f), new Vector2(-790f, 430f));

            var bottomGlow = WordSentenceClickUi.AddCircle(
                "Bottom Soft Circle",
                parent,
                new Color(1f, 0.98f, 0.91f, 0.34f),
                true);
            bottomGlow.raycastTarget = false;
            WordSentenceClickUi.Center(bottomGlow.rectTransform, new Vector2(680f, 680f), new Vector2(830f, -430f));

        }

        private void BuildTitleMenu(RectTransform parent)
        {
            _titleMenuPanel = WordSentenceClickUi.AddRect("Visual Novel Title Menu", parent);
            WordSentenceClickUi.Center(_titleMenuPanel, new Vector2(560f, 440f), new Vector2(0f, -168f));

            _titleStartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Start",
                "\uc2dc\uc791\ud558\uae30",
                new Vector2(0f, 120f),
                new Color(1f, 0.42f, 0.54f, 1f),
                true);

            _titleFlowchartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Flowchart",
                "\ud750\ub984\ub3c4",
                new Vector2(0f, 40f),
                new Color(1f, 0.98f, 0.94f, 0.96f));

            _titleConfigButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Config",
                "\ud658\uacbd\uc124\uc815",
                new Vector2(0f, -40f),
                new Color(1f, 0.98f, 0.94f, 0.96f));

            _titleExitButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Exit",
                "\uac8c\uc784 \uc885\ub8cc",
                new Vector2(0f, -120f),
                new Color(1f, 0.98f, 0.94f, 0.96f));
        }

        private RectTransform CreateTitleMenuButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 offset,
            Color accentColor,
            bool primary = false)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", parent, new Color(0.42f, 0.08f, 0.1f, 0.13f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(466f, 66f), offset + new Vector2(0f, -6f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, parent, accentColor);
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(460f, 62f), offset);
            var buttonOutline = buttonImage.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = new Color32(77, 23, 12, 255);
            buttonOutline.effectDistance = new Vector2(2f, -2f);

            var labelText = WordSentenceClickUi.AddText(
                name + " Label",
                button,
                label,
                27,
                TextAnchor.MiddleCenter,
                primary ? Color.white : new Color(0.46f, 0.12f, 0.17f, 1f),
                FontStyle.Bold);
            labelText.resizeTextForBestFit = false;
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Stretch(labelText.rectTransform, 42f, 42f, 8f, 8f);

            if (primary)
            {
                var shine = WordSentenceClickUi.AddPillPanel(name + " Shine", button, new Color(1f, 1f, 1f, 0.2f));
                WordSentenceClickUi.StretchHorizontalFromTop(shine.rectTransform, 44f, 44f, 7f, 10f);
                shine.transform.SetAsFirstSibling();
            }

            WordSentenceClickUi.AddPressFeedback(button);
            return button;
        }

        private void ShowTitleMenu(string message)
        {
            if (_titleMenuPanel != null)
            {
                _titleMenuPanel.gameObject.SetActive(true);
            }

            SetTitleMessage(message);
        }

        private void ShowStartScreen()
        {
            if (_startPanel != null)
            {
                _startPanel.SetActive(true);
            }

            ShowTitleMenu(string.Empty);
        }

        private void SetTitleMessage(string message)
        {
        }

        private static void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void StartWordGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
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
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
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
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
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

        private void StartMomoTalkGame(bool useScenarioMemory = false)
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Momo Talk Chat Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            if (useScenarioMemory)
            {
                var memory = Resources.Load<TextAsset>(GaeunScenarioMemoryResourcePath);
                _momoTalkGame.ConfigureChapter4ContactSelect(memory != null ? memory.text : string.Empty);
            }
            else
            {
                _momoTalkGame.ConfigureChapter2ScriptedPhone();
            }

            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartFavoriteGameQuestionGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);
            StartFavoriteGameQuestionGameCore();
        }

        private void StartPresentationGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);
            StartPresentationGameCore();
        }

        private void StartVisualNovelRoute(string sceneId, bool showFlowchart)
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null || _cardPresentationGame != null || _routeGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Visual Novel Route Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _routeGame = gameRoot.AddComponent<VisualNovelRouteGame>();
            _routeGame.ExitRequested += HandleRouteExitRequested;
            _routeGame.MiniGameRequested += HandleRouteMiniGameRequested;
            _routeGame.Begin(sceneId, showFlowchart);
        }

        private void HandleRouteExitRequested()
        {
            CloseGame("RouteClosed");
        }

        private void HandleRouteMiniGameRequested(string miniGameKind)
        {
            if (_routeGame == null ||
                _routeSuspendedByMiniGame ||
                _wordGame != null ||
                _thoughtGame != null ||
                _loveShoutGame != null ||
                _momoTalkGame != null ||
                _cardPresentationGame != null)
            {
                return;
            }

            _routeSuspendedByMiniGame = true;
            _routeGame.gameObject.SetActive(false);

            switch ((miniGameKind ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "word":
                    StartWordGameFromRoute();
                    break;
                case "thought":
                    StartThoughtGameFromRoute();
                    break;
                case "chat":
                case "gaeun":
                case "gaeuntalk":
                    StartGaeunMemoryTalkGameFromRoute();
                    break;
                case "message":
                case "momotalk":
                case "check":
                    StartMessageCheckGameFromRoute();
                    break;
                case "favorite":
                case "favoritegame":
                case "phone":
                    StartFavoriteGameQuestionGameFromRoute();
                    break;
                case "presentation":
                    StartPresentationGameFromRoute();
                    break;
                case "love":
                case "shout":
                    StartLoveShoutGameFromRoute();
                    break;
                default:
                    StartWordGameFromRoute();
                    break;
            }
        }

        private void HandleGameCompleted(string resultKey)
        {
            if (_routeSuspendedByMiniGame && _routeGame != null)
            {
                _routeGame.ApplyMiniGameResult(resultKey);
                CloseActiveMiniGame();
                _routeSuspendedByMiniGame = false;
                _routeGame.gameObject.SetActive(true);
                return;
            }

            CloseGame(resultKey);
        }

        private void StartWordGameFromRoute()
        {
            var gameRoot = new GameObject("Route Sample Word Mini Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _wordGame = gameRoot.AddComponent<WordSentenceClickGame>();
            _wordGame.Configure(_wordConfig.GetRound(0));
            _wordGame.Completed += HandleGameCompleted;
            _wordGame.Begin();
        }

        private void StartThoughtGameFromRoute()
        {
            var gameRoot = new GameObject("Route Sample Thought Mini Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _thoughtGame = gameRoot.AddComponent<ThoughtTypingGame>();
            _thoughtGame.Configure(_thoughtConfig.GetRound(0));
            _thoughtGame.Completed += HandleGameCompleted;
            _thoughtGame.Begin();
        }

        private void StartLoveShoutGameFromRoute()
        {
            var gameRoot = new GameObject("Route Sample Love Shout Mini Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _loveShoutGame = gameRoot.AddComponent<LoveShoutGame>();
            _loveShoutGame.Completed += HandleGameCompleted;
            _loveShoutGame.Begin();
        }

        private void StartFavoriteGameQuestionGameFromRoute()
        {
            StartFavoriteGameQuestionGameCore();
        }

        private void StartGaeunMemoryTalkGameFromRoute()
        {
            var gameRoot = new GameObject("Route Gaeun Memory Talk Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            var memory = Resources.Load<TextAsset>(GaeunScenarioMemoryResourcePath);
            _momoTalkGame.ConfigureRouteGaeunChat(memory != null ? memory.text : string.Empty);
            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartMessageCheckGameFromRoute()
        {
            var gameRoot = new GameObject("Route Message Check Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            _momoTalkGame.ConfigureMessageCheck();
            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartPresentationGameFromRoute()
        {
            StartPresentationGameCore();
        }

        private void StartFavoriteGameQuestionGameCore()
        {
            var gameRoot = new GameObject("Favorite Game Question Mini Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            _momoTalkGame.ConfigureFavoriteGameQuestion();
            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartPresentationGameCore()
        {
            var gameRoot = new GameObject("Card Presentation Mini Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _cardPresentationGame = gameRoot.AddComponent<CardPresentationMiniGame>();
            _cardPresentationGame.Completed += HandleGameCompleted;
            _cardPresentationGame.Begin();
        }

        private void CloseGame(string resultKey)
        {
            _routeSuspendedByMiniGame = false;
            CloseActiveMiniGame();

            if (_routeGame != null)
            {
                _routeGame.ExitRequested -= HandleRouteExitRequested;
                _routeGame.MiniGameRequested -= HandleRouteMiniGameRequested;
                Destroy(_routeGame.gameObject);
                _routeGame = null;
            }

            ShowStartScreen();
        }

        private void CloseActiveMiniGame()
        {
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

            if (_momoTalkGame != null)
            {
                _momoTalkGame.Completed -= HandleGameCompleted;
                Destroy(_momoTalkGame.gameObject);
                _momoTalkGame = null;
            }

            if (_cardPresentationGame != null)
            {
                _cardPresentationGame.Completed -= HandleGameCompleted;
                Destroy(_cardPresentationGame.gameObject);
                _cardPresentationGame = null;
            }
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
                4 => Keyboard.current.digit4Key.wasPressedThisFrame ||
                     Keyboard.current.numpad4Key.wasPressedThisFrame,
                5 => Keyboard.current.digit5Key.wasPressedThisFrame ||
                     Keyboard.current.numpad5Key.wasPressedThisFrame,
                6 => Keyboard.current.digit6Key.wasPressedThisFrame ||
                     Keyboard.current.numpad6Key.wasPressedThisFrame,
                7 => Keyboard.current.digit7Key.wasPressedThisFrame ||
                     Keyboard.current.numpad7Key.wasPressedThisFrame,
                _ => false
            };
        }

        private static bool WasConfirmPressed()
        {
            if (Keyboard.current == null)
            {
                return false;
            }

            return Keyboard.current.enterKey.wasPressedThisFrame ||
                   Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                   Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        private static bool WasClicked(RectTransform button)
        {
            return button != null &&
                   WordSentenceClickUi.TryGetPrimaryRelease(out var clickPosition) &&
                   RectTransformUtility.RectangleContainsScreenPoint(button, clickPosition, null);
        }
    }
}
