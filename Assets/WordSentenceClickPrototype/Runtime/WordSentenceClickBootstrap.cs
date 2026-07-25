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
        private RectTransform _titleMenuPanel;
        private RectTransform _miniSelectPanel;
        private RectTransform _titleStartButton;
        private RectTransform _titleFlowchartButton;
        private RectTransform _titleConfigButton;
        private RectTransform _titleExitButton;
        private RectTransform _wordButton;
        private RectTransform _thoughtButton;
        private RectTransform _loveShoutButton;
        private RectTransform _momoTalkButton;
        private RectTransform _miniBackButton;
        private Text _lastResultText;
        private WordSentenceClickConfig _wordConfig;
        private ThoughtTypingConfig _thoughtConfig;
        private WordSentenceClickGame _wordGame;
        private ThoughtTypingGame _thoughtGame;
        private LoveShoutGame _loveShoutGame;
        private MomoTalkChatGame _momoTalkGame;
        private bool IsMiniSelectOpen => _miniSelectPanel != null && _miniSelectPanel.gameObject.activeSelf;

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
            if (_wordGame == null && _thoughtGame == null && _loveShoutGame == null && _momoTalkGame == null)
            {
                if (IsMiniSelectOpen)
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

                    if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                        WasClicked(_miniBackButton))
                    {
                        ShowTitleMenu(string.Empty);
                        return;
                    }

                    return;
                }

                if (WasConfirmPressed() || WasClicked(_titleStartButton))
                {
                    ShowMiniGameSelect();
                    return;
                }

                if (WasClicked(_titleFlowchartButton))
                {
                    SetTitleMessage("FLOWCHART: \ub098\uc911\uc5d0 \ubd84\uae30 \uc774\ub3d9 \uba54\ub274\ub85c \uc5f0\uacb0\ud558\uba74 \ub3fc.");
                    return;
                }

                if (WasClicked(_titleConfigButton))
                {
                    SetTitleMessage("CONFIG: \uae00\uc790 \uc18d\ub3c4, \uc74c\ub7c9, \ud654\uba74 \uc124\uc815 \uba54\ub274 \uc790\ub9ac\uc57c.");
                    return;
                }

                if (WasClicked(_titleExitButton))
                {
                    SetTitleMessage("EXIT: \uc5d0\ub514\ud130\uc5d0\uc11c\ub294 \uc885\ub8cc\ud558\uc9c0 \uc54a\uace0 \ud0c0\uc774\ud2c0\uc5d0 \uba38\ubb3c\ub7ec.");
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
            _startPanel = WordSentenceClickUi.AddTitleGradient("Title Panel", _root).gameObject;
            var startRect = _startPanel.GetComponent<RectTransform>();
            WordSentenceClickUi.Stretch(startRect, 0f, 0f, 0f, 0f);

            AddTitleDecorations(startRect);
            AddTitleArtwork(startRect);

            var logoGlow = WordSentenceClickUi.AddCircle(
                "Logo Glow",
                startRect,
                new Color(1f, 0.48f, 0.72f, 0.12f),
                true);
            WordSentenceClickUi.Center(logoGlow.rectTransform, new Vector2(690f, 690f), new Vector2(540f, 172f));

            var logoPlate = WordSentenceClickUi.AddRoundedPanel(
                "Logo Plate",
                startRect,
                new Color(1f, 1f, 1f, 0.94f));
            WordSentenceClickUi.Center(logoPlate.rectTransform, new Vector2(860f, 326f), new Vector2(510f, 210f));

            var logoPlateRect = logoPlate.rectTransform;
            var topLace = WordSentenceClickUi.AddPillPanel(
                "Logo Top Lace",
                logoPlateRect,
                new Color(1f, 0.46f, 0.68f, 0.82f));
            WordSentenceClickUi.StretchHorizontalFromTop(topLace.rectTransform, 44f, 44f, 28f, 12f);

            var bottomLace = WordSentenceClickUi.AddPillPanel(
                "Logo Bottom Lace",
                logoPlateRect,
                new Color(0.54f, 0.36f, 0.96f, 0.58f));
            WordSentenceClickUi.StretchHorizontalFromBottom(bottomLace.rectTransform, 74f, 74f, 28f, 10f);

            AddDot(logoPlateRect, new Vector2(-366f, 108f), 20f, new Color(1f, 0.36f, 0.58f, 0.88f));
            AddDot(logoPlateRect, new Vector2(354f, -102f), 22f, new Color(0.3f, 0.62f, 1f, 0.78f));

            var label = WordSentenceClickUi.AddPillPanel(
                "Title Label",
                startRect,
                new Color(1f, 0.34f, 0.58f, 1f));
            WordSentenceClickUi.Center(label.rectTransform, new Vector2(456f, 50f), new Vector2(510f, 380f));

            var labelText = WordSentenceClickUi.AddText(
                "Title Label Text",
                label.transform,
                "Jaemitnek Visual Novel",
                24,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(labelText.rectTransform, 24f, 24f, 6f, 6f);

            var titleShadow = WordSentenceClickUi.AddText(
                "Title Shadow",
                startRect,
                "\uc7ac\ubc0c\ub125\uc5d0\uc11c\n\uc0ac\ub791\uc744 \ucd94\uad6c\ud558\uba74\n\uc548 \ub418\ub294 \uac78\uae4c..?",
                66,
                TextAnchor.MiddleCenter,
                new Color(0.48f, 0.18f, 0.58f, 0.22f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(titleShadow.rectTransform, new Vector2(820f, 246f), new Vector2(514f, 210f));

            var titleGlowText = WordSentenceClickUi.AddText(
                "Title Glow Text",
                startRect,
                "\uc7ac\ubc0c\ub125\uc5d0\uc11c\n\uc0ac\ub791\uc744 \ucd94\uad6c\ud558\uba74\n\uc548 \ub418\ub294 \uac78\uae4c..?",
                64,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.74f, 0.88f, 0.12f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(titleGlowText.rectTransform, new Vector2(820f, 246f), new Vector2(510f, 226f));

            var title = WordSentenceClickUi.AddText(
                "Title",
                startRect,
                "\uc7ac\ubc0c\ub125\uc5d0\uc11c\n\uc0ac\ub791\uc744 \ucd94\uad6c\ud558\uba74\n\uc548 \ub418\ub294 \uac78\uae4c..?",
                64,
                TextAnchor.MiddleCenter,
                new Color(0.9f, 0.08f, 0.48f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(820f, 242f), new Vector2(510f, 216f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Color.white;
            titleOutline.effectDistance = new Vector2(4f, -4f);
            var titleShadowEffect = title.gameObject.AddComponent<Shadow>();
            titleShadowEffect.effectColor = new Color(0.45f, 0.12f, 0.64f, 0.32f);
            titleShadowEffect.effectDistance = new Vector2(0f, -3f);

            BuildTitleMenu(startRect);
            BuildMiniSelect(startRect);

            _lastResultText = WordSentenceClickUi.AddText(
                "Last Result",
                startRect,
                string.Empty,
                22,
                TextAnchor.MiddleCenter,
                new Color(0.88f, 0.45f, 0.36f, 1f));
            WordSentenceClickUi.Center(_lastResultText.rectTransform, new Vector2(820f, 42f), new Vector2(510f, -506f));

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
            WordSentenceClickUi.Center(_titleMenuPanel, new Vector2(560f, 540f), new Vector2(510f, -214f));

            var menuLine = WordSentenceClickUi.AddPillPanel(
                "Title Menu Accent",
                _titleMenuPanel,
                new Color(0.64f, 0.28f, 0.78f, 0.96f));
            WordSentenceClickUi.Center(menuLine.rectTransform, new Vector2(470f, 8f), new Vector2(0f, 252f));

            _titleStartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Start",
                "START",
                new Vector2(0f, 116f),
                new Color(1f, 0.36f, 0.58f, 1f));

            _titleFlowchartButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Flowchart",
                "FLOWCHART",
                new Vector2(0f, 42f),
                new Color(0.36f, 0.78f, 0.82f, 1f));

            _titleConfigButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Config",
                "CONFIG",
                new Vector2(0f, -32f),
                new Color(0.54f, 0.78f, 0.46f, 1f));

            _titleExitButton = CreateTitleMenuButton(
                _titleMenuPanel,
                "Title Menu Exit",
                "EXIT",
                new Vector2(0f, -106f),
                new Color(0.8f, 0.62f, 0.7f, 1f));
        }

        private void BuildMiniSelect(RectTransform parent)
        {
            var selectImage = WordSentenceClickUi.AddRoundedPanel(
                "Start Scene Select",
                parent,
                new Color(1f, 1f, 1f, 0.84f));
            _miniSelectPanel = selectImage.rectTransform;
            WordSentenceClickUi.Center(_miniSelectPanel, new Vector2(700f, 820f), new Vector2(510f, -92f));

            var accent = WordSentenceClickUi.AddPillPanel(
                "Mini Select Accent",
                _miniSelectPanel,
                new Color(1f, 0.44f, 0.65f, 0.78f));
            WordSentenceClickUi.StretchHorizontalFromTop(accent.rectTransform, 46f, 46f, 44f, 14f);

            var heading = WordSentenceClickUi.AddText(
                "Mini Select Heading",
                _miniSelectPanel,
                "START",
                46,
                TextAnchor.MiddleCenter,
                new Color(0.4f, 0.28f, 0.43f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(heading.rectTransform, new Vector2(620f, 62f), new Vector2(0f, 358f));

            var prompt = WordSentenceClickUi.AddText(
                "Mini Select Prompt",
                _miniSelectPanel,
                "1 / 2 / 3 / 4 \ud0a4 \ub610\ub294 \uba54\ub274 \ud074\ub9ad",
                22,
                TextAnchor.MiddleCenter,
                new Color(0.62f, 0.5f, 0.62f, 1f));
            WordSentenceClickUi.UseLightFont(prompt);
            WordSentenceClickUi.Center(prompt.rectTransform, new Vector2(620f, 38f), new Vector2(0f, 312f));

            _wordButton = CreateStartButton(
                _miniSelectPanel,
                "Start Word Scene Button",
                "1",
                "\ubb38\uc7a5 \ub9cc\ub4e4\uae30",
                "\ub2e8\uc5b4\ub97c \uace8\ub77c \ubb38\uc7a5\uc744 \uc644\uc131",
                new Vector2(0f, 210f),
                new Color(1f, 0.45f, 0.62f, 1f));

            _thoughtButton = CreateStartButton(
                _miniSelectPanel,
                "Start Thought Scene Button",
                "2",
                "\uc7a1\uc0dd\uac01 \uc81c\uac70",
                "\uad6c\ub984 \uc18d \ub2e8\uc5b4\ub97c \uc785\ub825",
                new Vector2(0f, 84f),
                new Color(0.48f, 0.64f, 1f, 1f));

            _loveShoutButton = CreateStartButton(
                _miniSelectPanel,
                "Start Love Shout Scene Button",
                "3",
                "\uc0ac\ub791\ud574 \uc678\uce58\uae30",
                "\ucd5c\uace0 \ub370\uc2dc\ubca8\ub85c \ud638\uac10\ub3c4 \uc0c1\uc2b9",
                new Vector2(0f, -42f),
                new Color(1f, 0.62f, 0.28f, 1f));

            _momoTalkButton = CreateStartButton(
                _miniSelectPanel,
                "Start Momo Talk Scene Button",
                "4",
                "\ud1a1 \ud655\uc778",
                "\uac00\uc740\uc758 \uba54\uc2dc\uc9c0\ub97c \ud655\uc778",
                new Vector2(0f, -168f),
                new Color(0.96f, 0.36f, 0.6f, 1f));

            _miniBackButton = CreateTitleMenuButton(
                _miniSelectPanel,
                "Mini Select Back",
                "BACK",
                new Vector2(0f, -340f),
                new Color(0.78f, 0.62f, 0.86f, 1f));

            _miniSelectPanel.gameObject.SetActive(false);
        }

        private RectTransform CreateTitleMenuButton(
            RectTransform parent,
            string name,
            string englishLabel,
            Vector2 offset,
            Color accentColor)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", parent, new Color(0.26f, 0.08f, 0.34f, 0.34f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(454f, 48f), offset + new Vector2(0f, -5f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, parent, new Color(0.42f, 0.2f, 0.56f, 1f));
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(454f, 48f), offset);

            var leftGem = WordSentenceClickUi.AddCircle(name + " Left Gem", button, new Color(1f, 0.92f, 1f, 0.95f));
            WordSentenceClickUi.Center(leftGem.rectTransform, new Vector2(22f, 22f), new Vector2(-206f, 0f));

            var rightGem = WordSentenceClickUi.AddCircle(name + " Right Gem", button, new Color(1f, 0.92f, 1f, 0.95f));
            WordSentenceClickUi.Center(rightGem.rectTransform, new Vector2(22f, 22f), new Vector2(206f, 0f));

            var leftAccent = WordSentenceClickUi.AddCircle(name + " Left Accent", button, accentColor);
            WordSentenceClickUi.Center(leftAccent.rectTransform, new Vector2(10f, 10f), new Vector2(-206f, 0f));

            var rightAccent = WordSentenceClickUi.AddCircle(name + " Right Accent", button, accentColor);
            WordSentenceClickUi.Center(rightAccent.rectTransform, new Vector2(10f, 10f), new Vector2(206f, 0f));

            var englishText = WordSentenceClickUi.AddText(
                name + " English",
                button,
                englishLabel,
                24,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(englishText.rectTransform, 50f, 50f, 6f, 6f);
            var englishOutline = englishText.gameObject.AddComponent<Outline>();
            englishOutline.effectColor = new Color(0.14f, 0.04f, 0.22f, 0.92f);
            englishOutline.effectDistance = new Vector2(2f, -2f);

            var shine = WordSentenceClickUi.AddPillPanel(name + " Shine", button, new Color(1f, 1f, 1f, 0.12f));
            WordSentenceClickUi.StretchHorizontalFromTop(shine.rectTransform, 36f, 36f, 5f, 9f);
            shine.transform.SetAsFirstSibling();

            return button;
        }

        private RectTransform CreateStartButton(
            RectTransform parent,
            string name,
            string number,
            string label,
            string description,
            Vector2 offset,
            Color color)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", parent, new Color(0.65f, 0.35f, 0.42f, 0.22f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(574f, 112f), offset + new Vector2(0f, -9f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, parent, new Color(1f, 1f, 1f, 0.84f));
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(574f, 112f), offset);

            var numberBadge = WordSentenceClickUi.AddCircle(name + " Number Badge", button, color);
            WordSentenceClickUi.Center(numberBadge.rectTransform, new Vector2(76f, 76f), new Vector2(-218f, 0f));

            var numberText = WordSentenceClickUi.AddText(
                name + " Number",
                numberBadge.transform,
                number,
                34,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(numberText.rectTransform, 6f, 6f, 4f, 4f);

            var labelText = WordSentenceClickUi.AddText(
                name + " Label",
                button,
                label,
                32,
                TextAnchor.MiddleLeft,
                new Color(0.38f, 0.28f, 0.39f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(labelText.rectTransform, 116f, 28f, 14f, 52f);

            var descriptionText = WordSentenceClickUi.AddText(
                name + " Description",
                button,
                description,
                20,
                TextAnchor.MiddleLeft,
                new Color(0.58f, 0.5f, 0.6f, 1f));
            WordSentenceClickUi.UseLightFont(descriptionText);
            WordSentenceClickUi.Stretch(descriptionText.rectTransform, 116f, 28f, 56f, 18f);

            var highlight = WordSentenceClickUi.AddPillPanel(name + " Highlight", button, new Color(1f, 1f, 1f, 0.38f));
            WordSentenceClickUi.StretchHorizontalFromTop(highlight.rectTransform, 32f, 32f, 9f, 18f);
            highlight.transform.SetAsFirstSibling();

            return button;
        }

        private static void AddTitleDecorations(RectTransform parent)
        {
            AddGlow(parent, "Pink Glow", new Color(1f, 0.42f, 0.66f, 0.1f), new Vector2(520f, 520f), new Vector2(-760f, 324f));
            AddGlow(parent, "Blue Glow", new Color(0.45f, 0.82f, 1f, 0.1f), new Vector2(620f, 620f), new Vector2(690f, 310f));
            AddGlow(parent, "Orange Glow", new Color(1f, 0.69f, 0.36f, 0.1f), new Vector2(560f, 560f), new Vector2(580f, -318f));

            AddDot(parent, new Vector2(-840f, -238f), 34f, new Color(1f, 0.42f, 0.64f, 0.82f));
            AddDot(parent, new Vector2(-706f, -324f), 22f, new Color(1f, 0.68f, 0.12f, 0.84f));
            AddDot(parent, new Vector2(-238f, 388f), 28f, new Color(0.22f, 0.68f, 1f, 0.82f));
            AddDot(parent, new Vector2(146f, 292f), 18f, new Color(1f, 0.54f, 0.74f, 0.9f));
            AddDot(parent, new Vector2(848f, -248f), 28f, new Color(0.32f, 0.58f, 1f, 0.84f));
            AddDot(parent, new Vector2(718f, 408f), 18f, new Color(1f, 0.84f, 0.28f, 0.9f));

            var ribbon = WordSentenceClickUi.AddPillPanel("Bottom Ribbon", parent, new Color(1f, 0.54f, 0.72f, 0.5f));
            WordSentenceClickUi.Center(ribbon.rectTransform, new Vector2(2100f, 112f), new Vector2(0f, -470f));
        }

        private static void AddGlow(RectTransform parent, string name, Color color, Vector2 size, Vector2 offset)
        {
            var glow = WordSentenceClickUi.AddCircle(name, parent, color, true);
            WordSentenceClickUi.Center(glow.rectTransform, size, offset);
        }

        private static void AddDot(RectTransform parent, Vector2 offset, float size, Color color)
        {
            var dot = WordSentenceClickUi.AddCircle("Title Dot", parent, color);
            WordSentenceClickUi.Center(dot.rectTransform, new Vector2(size, size), offset);
        }

        private void ShowTitleMenu(string message)
        {
            if (_titleMenuPanel != null)
            {
                _titleMenuPanel.gameObject.SetActive(true);
            }

            if (_miniSelectPanel != null)
            {
                _miniSelectPanel.gameObject.SetActive(false);
            }

            SetTitleMessage(message);
        }

        private void ShowMiniGameSelect()
        {
            if (_titleMenuPanel != null)
            {
                _titleMenuPanel.gameObject.SetActive(false);
            }

            if (_miniSelectPanel != null)
            {
                _miniSelectPanel.gameObject.SetActive(true);
            }

            SetTitleMessage(string.Empty);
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
            if (_lastResultText != null)
            {
                _lastResultText.text = message;
            }
        }

        private void StartWordGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null)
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
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null)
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
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null)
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

        private void StartMomoTalkGame()
        {
            if (_wordGame != null || _thoughtGame != null || _loveShoutGame != null || _momoTalkGame != null)
            {
                return;
            }

            _startPanel.SetActive(false);

            var gameRoot = new GameObject("Momo Talk Chat Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            _momoTalkGame.Begin();
        }

        private void HandleGameCompleted(string resultKey)
        {
            CloseGame(resultKey);
        }

        private void CloseGame(string resultKey)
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
                Destroy(_momoTalkGame.gameObject);
                _momoTalkGame = null;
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
                4 => Keyboard.current.digit4Key.wasPressedThisFrame ||
                     Keyboard.current.numpad4Key.wasPressedThisFrame,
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
                   WordSentenceClickUi.TryGetPrimaryClick(out var clickPosition) &&
                   RectTransformUtility.RectangleContainsScreenPoint(button, clickPosition, null);
        }
    }
}
