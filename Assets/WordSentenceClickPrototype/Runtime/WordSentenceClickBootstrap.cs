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
        private RectTransform _titleMiniGamePanel;
        private RectTransform _titleStartButton;
        private RectTransform _titleFlowchartButton;
        private RectTransform _titleConfigButton;
        private RectTransform _titleExitButton;
        private RectTransform _wordButton;
        private RectTransform _thoughtButton;
        private RectTransform _loveShoutButton;
        private RectTransform _momoTalkButton;
        private RectTransform _gaeunMemoryTalkButton;
        private RectTransform _favoriteGameQuestionButton;
        private RectTransform _presentationButton;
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

                if (WasNumberPressed(4) || WasClicked(_momoTalkButton))
                {
                    StartMomoTalkGame();
                    return;
                }

                if (WasNumberPressed(5) || WasClicked(_gaeunMemoryTalkButton))
                {
                    StartMomoTalkGame(true);
                    return;
                }

                if (WasNumberPressed(6) || WasClicked(_favoriteGameQuestionButton))
                {
                    StartFavoriteGameQuestionGame();
                    return;
                }

                if (WasNumberPressed(7) || WasClicked(_presentationButton))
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

            AddTitleArtwork(startRect);

            var titleShadow = WordSentenceClickUi.AddText(
                "Title Shadow",
                startRect,
                "\uc7ac\ubc0c\ub125\uc5d0\uc11c\n\uc0ac\ub791\uc744 \ucd94\uad6c\ud558\uba74\n\uc548 \ub418\ub294 \uac78\uae4c..?",
                76,
                TextAnchor.MiddleCenter,
                new Color(0.38f, 0.12f, 0.46f, 0.34f),
                FontStyle.Bold);
            titleShadow.resizeTextForBestFit = false;
            titleShadow.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Center(titleShadow.rectTransform, new Vector2(900f, 280f), new Vector2(516f, 216f));

            var title = WordSentenceClickUi.AddText(
                "Title",
                startRect,
                "\uc7ac\ubc0c\ub125\uc5d0\uc11c\n\uc0ac\ub791\uc744 \ucd94\uad6c\ud558\uba74\n\uc548 \ub418\ub294 \uac78\uae4c..?",
                74,
                TextAnchor.MiddleCenter,
                new Color(0.95f, 0.07f, 0.46f, 1f),
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(900f, 280f), new Vector2(510f, 222f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Color.white;
            titleOutline.effectDistance = new Vector2(5f, -5f);
            var titleShadowEffect = title.gameObject.AddComponent<Shadow>();
            titleShadowEffect.effectColor = new Color(0.38f, 0.08f, 0.48f, 0.26f);
            titleShadowEffect.effectDistance = new Vector2(1f, -2f);

            BuildTitleMenu(startRect);
            BuildTitleMiniGames(startRect);
        }

        private static void AddTitleArtwork(RectTransform parent)
        {
            var artworkImage = WordSentenceClickUi.AddPanel("Title Artwork", parent, new Color(1f, 1f, 1f, 0f));
            artworkImage.raycastTarget = false;
            WordSentenceClickUi.Center(artworkImage.rectTransform, new Vector2(1040f, 1120f), new Vector2(-530f, -26f));

            var artworkSprite = Resources.Load<Sprite>("WordSentenceClickPrototype/TitleArtwork");
            if (artworkSprite == null)
            {
                var artworkTexture = Resources.Load<Texture2D>("WordSentenceClickPrototype/TitleArtwork");
                if (artworkTexture != null)
                {
                    artworkSprite = Sprite.Create(
                        artworkTexture,
                        new Rect(0f, 0f, artworkTexture.width, artworkTexture.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }
            }

            if (artworkSprite != null)
            {
                artworkImage.sprite = artworkSprite;
                artworkImage.color = Color.white;
                artworkImage.preserveAspect = true;
            }
        }

        private void BuildTitleMenu(RectTransform parent)
        {
            _titleMenuPanel = WordSentenceClickUi.AddRect("Visual Novel Title Menu", parent);
            WordSentenceClickUi.Center(_titleMenuPanel, new Vector2(600f, 520f), new Vector2(510f, -224f));

            _titleStartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Start",
                "START",
                new Vector2(0f, 120f),
                new Color(0.96f, 0.48f, 0.63f, 1f));

            _titleFlowchartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Flowchart",
                "FLOWCHART",
                new Vector2(0f, 40f),
                new Color(0.98f, 0.58f, 0.7f, 1f));

            _titleConfigButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Config",
                "CONFIG",
                new Vector2(0f, -40f),
                new Color(0.94f, 0.42f, 0.58f, 1f));

            _titleExitButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Exit",
                "EXIT",
                new Vector2(0f, -120f),
                new Color(0.91f, 0.81f, 0.85f, 1f));
        }

        private void BuildTitleMiniGames(RectTransform parent)
        {
            _titleMiniGamePanel = WordSentenceClickUi.AddRect("Title Mini Games", parent);
            WordSentenceClickUi.Center(_titleMiniGamePanel, new Vector2(850f, 700f), new Vector2(-520f, -168f));

            var accent = WordSentenceClickUi.AddPillPanel(
                "Title Mini Games Accent",
                _titleMiniGamePanel,
                new Color(0.9f, 0.2f, 0.43f, 1f));
            WordSentenceClickUi.StretchHorizontalFromTop(accent.rectTransform, 18f, 650f, 22f, 10f);

            var heading = WordSentenceClickUi.AddText(
                "Title Mini Games Heading",
                _titleMiniGamePanel,
                "MINI GAMES",
                34,
                TextAnchor.MiddleLeft,
                new Color(0.79f, 0.09f, 0.33f, 1f),
                FontStyle.Bold);
            heading.resizeTextForBestFit = false;
            WordSentenceClickUi.StretchHorizontalFromTop(heading.rectTransform, 22f, 22f, 38f, 48f);

            var prompt = WordSentenceClickUi.AddText(
                "Title Mini Games Prompt",
                _titleMiniGamePanel,
                "숫자키 1~7 또는 카드를 눌러 바로 시작",
                19,
                TextAnchor.MiddleLeft,
                new Color(0.56f, 0.5f, 0.54f, 1f));
            WordSentenceClickUi.UseLightFont(prompt);
            prompt.resizeTextForBestFit = false;
            WordSentenceClickUi.StretchHorizontalFromTop(prompt.rectTransform, 22f, 22f, 82f, 36f);

            _wordButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Word Scene Button",
                "1",
                "\ubb38\uc7a5 \ub9cc\ub4e4\uae30",
                "\ub2e8\uc5b4\ub97c \uace8\ub77c \ubb38\uc7a5\uc744 \uc644\uc131",
                new Vector2(-214f, 170f),
                new Color(1f, 0.45f, 0.62f, 1f));

            _thoughtButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Thought Scene Button",
                "2",
                "\uc7a1\uc0dd\uac01 \uc81c\uac70",
                "\uad6c\ub984 \uc18d \ub2e8\uc5b4\ub97c \uc785\ub825",
                new Vector2(214f, 170f),
                new Color(0.98f, 0.58f, 0.7f, 1f));

            _loveShoutButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Love Shout Scene Button",
                "3",
                "\uc0ac\ub791\ud574 \uc678\uce58\uae30",
                "\ucd5c\uace0 \ub370\uc2dc\ubca8\ub85c \ud638\uac10\ub3c4 \uc0c1\uc2b9",
                new Vector2(-214f, 24f),
                new Color(0.94f, 0.42f, 0.58f, 1f));

            _momoTalkButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Momo Talk Scene Button",
                "4",
                "\uac00\uc740 \ud1a1 \ub300\ud654",
                "\uba54\uc2dc\uc9c0\ub85c \uc810\uc218\uc640 \ud638\uac10\ub3c4 \ud655\uc778",
                new Vector2(214f, 24f),
                new Color(0.96f, 0.36f, 0.6f, 1f));

            _gaeunMemoryTalkButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Gaeun Memory Talk Button",
                "5",
                "\uac00\uc740 \uae30\uc5b5 \ud1a1",
                "\ub300\ubcf8 \ud750\ub984\uc744 \uae30\uc5b5\ud55c LLM \ub300\ud654",
                new Vector2(-214f, -122f),
                new Color(0.9f, 0.2f, 0.43f, 1f));

            _favoriteGameQuestionButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Favorite Game Question Button",
                "6",
                "\uc88b\uc544\ud558\ub294 \uac8c\uc784",
                "\ub2f5\uc7a5\uc744 LLM\uc774 \ud3c9\uac00",
                new Vector2(214f, -122f),
                new Color(1f, 0.52f, 0.66f, 1f));

            _presentationButton = CreateMiniGameCard(
                _titleMiniGamePanel,
                "Start Presentation Button",
                "7",
                "\uac8c\uc784 \ubc1c\ud45c \uad6c\uc131",
                "\uc138 \uc7a5\uc758 \ubc1c\ud45c \uce74\ub4dc\ub97c \uc790\uc5f0\uc2a4\ub7fd\uac8c \uc5f0\uacb0",
                new Vector2(0f, -268f),
                new Color(0.96f, 0.48f, 0.63f, 1f));
        }

        private RectTransform CreateTitleMenuButton(
            RectTransform parent,
            string name,
            string englishLabel,
            Vector2 offset,
            Color accentColor)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", parent, new Color(0.25f, 0.08f, 0.32f, 0.22f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(506f, 70f), offset + new Vector2(0f, -7f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, parent, accentColor);
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(500f, 66f), offset);
            var buttonOutline = buttonImage.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = new Color(1f, 1f, 1f, 0.95f);
            buttonOutline.effectDistance = new Vector2(2f, -2f);

            var englishText = WordSentenceClickUi.AddText(
                name + " English",
                button,
                englishLabel,
                32,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            englishText.resizeTextForBestFit = false;
            englishText.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Stretch(englishText.rectTransform, 42f, 42f, 8f, 8f);
            var englishOutline = englishText.gameObject.AddComponent<Outline>();
            englishOutline.effectColor = new Color(0.14f, 0.04f, 0.22f, 0.92f);
            englishOutline.effectDistance = new Vector2(3f, -3f);

            var shine = WordSentenceClickUi.AddPillPanel(name + " Shine", button, new Color(1f, 1f, 1f, 0.2f));
            WordSentenceClickUi.StretchHorizontalFromTop(shine.rectTransform, 42f, 42f, 8f, 12f);
            shine.transform.SetAsFirstSibling();

            WordSentenceClickUi.AddPressFeedback(button);
            return button;
        }

        private RectTransform CreateMiniGameCard(
            RectTransform parent,
            string name,
            string number,
            string label,
            string description,
            Vector2 offset,
            Color color)
        {
            var shadow = WordSentenceClickUi.AddRoundedPanel(name + " Shadow", parent, new Color(0.79f, 0.09f, 0.33f, 0.1f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(384f, 118f), offset + new Vector2(0f, -8f));

            var buttonImage = WordSentenceClickUi.AddRoundedPanel(name, parent, new Color(1f, 1f, 1f, 0.98f));
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(376f, 112f), offset);
            var buttonOutline = buttonImage.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = new Color(color.r, color.g, color.b, 0.72f);
            buttonOutline.effectDistance = new Vector2(2f, -2f);

            var numberBadge = WordSentenceClickUi.AddCircle(name + " Number Badge", button, color);
            WordSentenceClickUi.Center(numberBadge.rectTransform, new Vector2(66f, 66f), new Vector2(-138f, 0f));

            var numberText = WordSentenceClickUi.AddText(
                name + " Number",
                numberBadge.transform,
                number,
                30,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            numberText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(numberText.rectTransform, 6f, 6f, 4f, 4f);

            var labelText = WordSentenceClickUi.AddText(
                name + " Label",
                button,
                label,
                27,
                TextAnchor.MiddleLeft,
                new Color(0.24f, 0.18f, 0.28f, 1f),
                FontStyle.Bold);
            labelText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(labelText.rectTransform, 98f, 20f, 14f, 52f);

            var descriptionText = WordSentenceClickUi.AddText(
                name + " Description",
                button,
                description,
                17,
                TextAnchor.MiddleLeft,
                new Color(0.38f, 0.33f, 0.42f, 1f));
            WordSentenceClickUi.UseLightFont(descriptionText);
            descriptionText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(descriptionText.rectTransform, 98f, 20f, 56f, 18f);

            var highlight = WordSentenceClickUi.AddPillPanel(name + " Highlight", button, new Color(1f, 1f, 1f, 0.42f));
            WordSentenceClickUi.StretchHorizontalFromTop(highlight.rectTransform, 22f, 22f, 8f, 18f);
            highlight.transform.SetAsFirstSibling();

            WordSentenceClickUi.AddPressFeedback(button);
            return button;
        }

        private void ShowTitleMenu(string message)
        {
            if (_titleMenuPanel != null)
            {
                _titleMenuPanel.gameObject.SetActive(true);
            }

            if (_titleMiniGamePanel != null)
            {
                _titleMiniGamePanel.gameObject.SetActive(true);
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
                _momoTalkGame.ConfigureRouteChapter4GaeunFirstText(memory != null ? memory.text : string.Empty);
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
                case "chapter4contact":
                case "contact":
                case "contactselect":
                    StartChapter4ContactSelectGameFromRoute();
                    break;
                case "gaeunfirst":
                    StartChapter4GaeunFirstTalkGameFromRoute();
                    break;
                case "minyongscript":
                case "minyong":
                    StartChapter4MinyongScriptGameFromRoute();
                    break;
                case "chat":
                case "gaeun":
                case "gaeuntalk":
                case "gaeunmemory":
                case "memory":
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

        private void StartChapter4GaeunFirstTalkGameFromRoute()
        {
            var gameRoot = new GameObject("Route Chapter 4 Gaeun First Talk Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            var memory = Resources.Load<TextAsset>(GaeunScenarioMemoryResourcePath);
            _momoTalkGame.ConfigureRouteChapter4GaeunFirstText(memory != null ? memory.text : string.Empty);
            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartChapter4MinyongScriptGameFromRoute()
        {
            var gameRoot = new GameObject("Route Chapter 4 Minyong Script Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            _momoTalkGame.ConfigureRouteChapter4MinyongScript();
            _momoTalkGame.Completed += HandleGameCompleted;
            _momoTalkGame.Begin();
        }

        private void StartChapter4ContactSelectGameFromRoute()
        {
            var gameRoot = new GameObject("Route Chapter 4 Contact Select Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            var memory = Resources.Load<TextAsset>(GaeunScenarioMemoryResourcePath);
            _momoTalkGame.ConfigureRouteChapter4ContactSelect(memory != null ? memory.text : string.Empty);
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
