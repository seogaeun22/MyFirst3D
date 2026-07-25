using System;
using System.Collections;
using System.Collections.Generic;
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
        private const string MiniGameBgmResourcePath = "WordSentenceClickPrototype/MiniGameBgm";

        [Header("Mini Game Transition")]
        [SerializeField, Tooltip("비어 있으면 Resources/WordSentenceClickPrototype/MiniGameBgm 오디오를 사용합니다.")]
        private AudioClip miniGameBgm;
        private RectTransform _root;
        private GameObject _startPanel;
        private RectTransform _titleMenuPanel;
        private RectTransform _titleStartButton;
        private RectTransform _titleFlowchartButton;
        private RectTransform _titleConfigButton;
        private RectTransform _titleExitButton;
        private RectTransform _configOverlay;
        private RectTransform _configCloseButton;
        private WordSentenceClickConfig _wordConfig;
        private ThoughtTypingConfig _thoughtConfig;
        private WordSentenceClickGame _wordGame;
        private ThoughtTypingGame _thoughtGame;
        private LoveShoutGame _loveShoutGame;
        private MomoTalkChatGame _momoTalkGame;
        private CardPresentationMiniGame _cardPresentationGame;
        private VisualNovelRouteGame _routeGame;
        private bool _routeSuspendedByMiniGame;
        private AudioSource _miniGameBgmSource;
        private Coroutine _miniGameTransitionRoutine;
        private GameObject _miniGameTransitionOverlay;
        private float _titleInputBlockedUntil;
        private static readonly List<RaycastResult> UiRaycastResults = new List<RaycastResult>();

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

            miniGameBgm ??= Resources.Load<AudioClip>(MiniGameBgmResourcePath);
            WordSentenceClickAudioSettings.EnsureLoaded();
            WordSentenceClickAudioSettings.Changed += ApplyAudioSettings;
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
            if (_configOverlay != null)
            {
                if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                    WasClicked(_configCloseButton))
                {
                    HideConfigMenu();
                }

                return;
            }

            if (_wordGame == null && _thoughtGame == null && _loveShoutGame == null && _momoTalkGame == null && _cardPresentationGame == null && _routeGame == null)
            {
                if (Time.unscaledTime < _titleInputBlockedUntil)
                {
                    return;
                }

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
                    ShowConfigMenu();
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
                if (_routeGame != null)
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

        private void ShowConfigMenu()
        {
            if (_configOverlay != null)
            {
                return;
            }

            WordSentenceClickAudioSettings.EnsureLoaded();

            var overlay = WordSentenceClickUi.AddPanel("Title Config Overlay", _root, new Color(0.22f, 0.08f, 0.12f, 0.24f));
            overlay.raycastTarget = true;
            _configOverlay = overlay.rectTransform;
            WordSentenceClickUi.Stretch(_configOverlay, 0f, 0f, 0f, 0f);

            var panel = WordSentenceClickUi.AddRoundedPanel("Title Config Panel", _configOverlay, new Color(1f, 1f, 1f, 0.98f));
            panel.raycastTarget = true;
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(820f, 560f), Vector2.zero);

            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.91f, 0.56f, 0.68f, 0.55f);
            outline.effectDistance = new Vector2(3f, -3f);

            var title = WordSentenceClickUi.AddText(
                "Title Config Header",
                panel.rectTransform,
                "환경설정",
                42,
                TextAnchor.MiddleCenter,
                new Color(0.79f, 0.09f, 0.33f, 1f),
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(620f, 64f), new Vector2(0f, 206f));

            var hint = WordSentenceClickUi.AddText(
                "Title Config Hint",
                panel.rectTransform,
                "바를 움직이거나 숫자를 직접 입력해줘",
                21,
                TextAnchor.MiddleCenter,
                new Color(0.56f, 0.5f, 0.54f, 1f));
            WordSentenceClickUi.UseLightFont(hint);
            hint.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(hint.rectTransform, new Vector2(620f, 40f), new Vector2(0f, 160f));

            AddVolumeControl(
                panel.rectTransform,
                "영상 소리",
                new Vector2(0f, 78f),
                () => WordSentenceClickAudioSettings.VideoVolume,
                WordSentenceClickAudioSettings.SetVideoVolume);
            AddVolumeControl(
                panel.rectTransform,
                "배경음악 소리",
                new Vector2(0f, -18f),
                () => WordSentenceClickAudioSettings.BgmVolume,
                WordSentenceClickAudioSettings.SetBgmVolume);
            AddVolumeControl(
                panel.rectTransform,
                "효과음 소리",
                new Vector2(0f, -114f),
                () => WordSentenceClickAudioSettings.SfxVolume,
                WordSentenceClickAudioSettings.SetSfxVolume);

            var closeButton = CreateTitleMenuButton(
                panel.rectTransform,
                "Title Config Close",
                "닫기",
                new Vector2(0f, -216f),
                new Color(1f, 0.42f, 0.54f, 1f),
                true);
            SetRaycastTargets(closeButton, false);

            var closeHitbox = WordSentenceClickUi.AddPanel("Title Config Close Hitbox", panel.rectTransform, new Color(1f, 1f, 1f, 0.001f));
            closeHitbox.raycastTarget = true;
            WordSentenceClickUi.Center(closeHitbox.rectTransform, new Vector2(560f, 96f), new Vector2(0f, -216f));
            closeHitbox.rectTransform.SetAsLastSibling();
            _configCloseButton = closeHitbox.rectTransform;
        }

        private void AddVolumeControl(
            RectTransform parent,
            string label,
            Vector2 offset,
            Func<float> getter,
            Action<float> setter)
        {
            var row = WordSentenceClickUi.AddRect("Config " + label + " Row", parent);
            WordSentenceClickUi.Center(row, new Vector2(700f, 76f), offset);

            var labelText = WordSentenceClickUi.AddText(
                "Config " + label + " Label",
                row,
                label,
                25,
                TextAnchor.MiddleLeft,
                new Color(0.22f, 0.2f, 0.22f, 1f),
                FontStyle.Bold);
            labelText.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(labelText.rectTransform, new Vector2(190f, 48f), new Vector2(-252f, 0f));

            var sliderRoot = WordSentenceClickUi.AddRect("Config " + label + " Slider", row);
            WordSentenceClickUi.Center(sliderRoot, new Vector2(350f, 42f), new Vector2(28f, 0f));

            var track = WordSentenceClickUi.AddPillPanel("Config " + label + " Slider Track", sliderRoot, new Color(1f, 0.89f, 0.93f, 1f));
            WordSentenceClickUi.Center(track.rectTransform, new Vector2(350f, 16f), Vector2.zero);

            var fillArea = WordSentenceClickUi.AddRect("Config " + label + " Slider Fill Area", sliderRoot);
            WordSentenceClickUi.Stretch(fillArea, 8f, 8f, 13f, 13f);

            var fill = WordSentenceClickUi.AddPillPanel("Config " + label + " Slider Fill", fillArea, new Color(0.9f, 0.2f, 0.43f, 1f));
            WordSentenceClickUi.Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);

            var handleArea = WordSentenceClickUi.AddRect("Config " + label + " Slider Handle Area", sliderRoot);
            WordSentenceClickUi.Stretch(handleArea, 8f, 8f, 0f, 0f);

            var handle = WordSentenceClickUi.AddCircle("Config " + label + " Slider Handle", handleArea, new Color(0.79f, 0.09f, 0.33f, 1f));
            handle.raycastTarget = true;
            WordSentenceClickUi.Center(handle.rectTransform, new Vector2(34f, 34f), Vector2.zero);

            var slider = sliderRoot.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            var inputRoot = WordSentenceClickUi.AddPillPanel("Config " + label + " Number Box", row, new Color(1f, 0.98f, 0.99f, 1f));
            inputRoot.raycastTarget = true;
            WordSentenceClickUi.Center(inputRoot.rectTransform, new Vector2(92f, 48f), new Vector2(292f, 0f));
            var inputOutline = inputRoot.gameObject.AddComponent<Outline>();
            inputOutline.effectColor = new Color(0.91f, 0.81f, 0.86f, 1f);
            inputOutline.effectDistance = new Vector2(2f, -2f);

            var inputText = WordSentenceClickUi.AddText(
                "Config " + label + " Number Text",
                inputRoot.rectTransform,
                string.Empty,
                24,
                TextAnchor.MiddleCenter,
                new Color(0.22f, 0.2f, 0.22f, 1f),
                FontStyle.Bold);
            inputText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(inputText.rectTransform, 10f, 10f, 4f, 4f);

            var input = inputRoot.gameObject.AddComponent<InputField>();
            input.textComponent = inputText;
            input.contentType = InputField.ContentType.IntegerNumber;
            input.characterLimit = 3;
            input.targetGraphic = inputRoot;

            var updating = false;
            void SetPercent(float percent)
            {
                var rounded = Mathf.Clamp(Mathf.RoundToInt(percent), 0, 100);
                updating = true;
                slider.value = rounded;
                input.text = rounded.ToString();
                setter(rounded / 100f);
                updating = false;
            }

            slider.onValueChanged.AddListener(value =>
            {
                if (updating)
                {
                    return;
                }

                SetPercent(value);
            });

            input.onEndEdit.AddListener(value =>
            {
                if (updating)
                {
                    return;
                }

                if (!int.TryParse(value, out var percent))
                {
                    percent = Mathf.RoundToInt(getter() * 100f);
                }

                SetPercent(percent);
            });

            SetPercent(getter() * 100f);
        }

        private void HideConfigMenu()
        {
            if (_configOverlay == null)
            {
                return;
            }

            Destroy(_configOverlay.gameObject);
            _configOverlay = null;
            _configCloseButton = null;
            _titleInputBlockedUntil = Time.unscaledTime + 0.2f;
        }

        private void ApplyAudioSettings()
        {
            if (_miniGameBgmSource != null)
            {
                _miniGameBgmSource.volume = WordSentenceClickAudioSettings.BgmVolume;
            }
        }

        private static void SetRaycastTargets(RectTransform target, bool enabled)
        {
            if (target == null)
            {
                return;
            }

            foreach (var graphic in target.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = enabled;
            }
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
            _routeGame.SetInputSuspended(true);
            if (ShouldSuppressRouteMiniGameTransition(miniGameKind))
            {
                StartRouteMiniGame(miniGameKind);
                Debug.Assert(
                    _wordGame != null ||
                    _thoughtGame != null ||
                    _loveShoutGame != null ||
                    _momoTalkGame != null ||
                    _cardPresentationGame != null,
                    $"{name}: '{miniGameKind}' 誘몃땲寃뚯엫???쒖옉?섏? 紐삵뻽?듬땲??");
                return;
            }

            _miniGameTransitionRoutine = StartCoroutine(PlayMiniGameTransition(miniGameKind));
        }

        private static bool ShouldSuppressRouteMiniGameTransition(string miniGameKind)
        {
            switch ((miniGameKind ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "chapter4contact":
                case "gaeunfirst":
                case "minyongscript":
                    return true;
                default:
                    return false;
            }
        }

        private IEnumerator PlayMiniGameTransition(string miniGameKind)
        {
            StartMiniGameBgm();

            _miniGameTransitionOverlay = new GameObject(
                "Mini Game Start Transition",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster));
            var transitionRect = _miniGameTransitionOverlay.GetComponent<RectTransform>();
            transitionRect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(transitionRect, 0f, 0f, 0f, 0f);

            var transitionCanvas = _miniGameTransitionOverlay.GetComponent<Canvas>();
            transitionCanvas.overrideSorting = true;
            transitionCanvas.sortingOrder = 7000;

            var whiteFade = WordSentenceClickUi.AddPanel(
                "White Fade",
                transitionRect,
                new Color(1f, 1f, 1f, 0f));
            whiteFade.raycastTarget = true;
            WordSentenceClickUi.Stretch(whiteFade.rectTransform, 0f, 0f, 0f, 0f);

            var title = WordSentenceClickUi.AddText(
                "Mini Game Start Text",
                transitionRect,
                "미니게임 스타트!",
                92,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(1100f, 160f), Vector2.zero);

            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.79f, 0.09f, 0.33f, 1f);
            outline.effectDistance = new Vector2(6f, -6f);
            var titleGroup = title.gameObject.AddComponent<CanvasGroup>();

            const float slideInDuration = 0.5f;
            const float holdDuration = 0.35f;
            const float fadeToWhiteDuration = 0.45f;
            const float revealDuration = 0.35f;
            var travel = Mathf.Max(1200f, _root.rect.width * 0.75f);
            var startPosition = new Vector2(-travel, 0f);
            var exitPosition = new Vector2(travel, 0f);
            title.rectTransform.anchoredPosition = startPosition;

            var elapsed = 0f;
            while (elapsed < slideInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.SmoothStep(0f, 1f, elapsed / slideInDuration);
                title.rectTransform.anchoredPosition =
                    Vector2.LerpUnclamped(startPosition, Vector2.zero, progress);
                yield return null;
            }

            title.rectTransform.anchoredPosition = Vector2.zero;
            yield return new WaitForSecondsRealtime(holdDuration);

            elapsed = 0f;
            while (elapsed < fadeToWhiteDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.SmoothStep(0f, 1f, elapsed / fadeToWhiteDuration);
                title.rectTransform.anchoredPosition =
                    Vector2.LerpUnclamped(Vector2.zero, exitPosition, progress);
                titleGroup.alpha = 1f - progress;
                whiteFade.color = new Color(1f, 1f, 1f, progress);
                yield return null;
            }

            titleGroup.alpha = 0f;
            whiteFade.color = Color.white;

            // 흰 화면 아래에서 UI를 먼저 만든 뒤 드러내야 첫 프레임 조립 과정이 보이지 않는다.
            StartRouteMiniGame(miniGameKind);
            Debug.Assert(
                _wordGame != null ||
                _thoughtGame != null ||
                _loveShoutGame != null ||
                _momoTalkGame != null ||
                _cardPresentationGame != null,
                $"{name}: '{miniGameKind}' 미니게임을 시작하지 못했습니다.");
            yield return null;

            elapsed = 0f;
            while (elapsed < revealDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.SmoothStep(0f, 1f, elapsed / revealDuration);
                whiteFade.color = new Color(1f, 1f, 1f, 1f - progress);
                yield return null;
            }

            Destroy(_miniGameTransitionOverlay);
            _miniGameTransitionOverlay = null;
            _miniGameTransitionRoutine = null;
        }

        private void StartRouteMiniGame(string miniGameKind)
        {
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
                case "chapter2selfie":
                case "selfiereport":
                    StartChapter2SelfieReportGameFromRoute();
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

        private void StartMiniGameBgm()
        {
            if (miniGameBgm == null)
            {
                Debug.LogWarning(
                    $"{name}: 미니게임 BGM이 없습니다. 인스펙터에 지정하거나 " +
                    $"Resources/{MiniGameBgmResourcePath}에 오디오 파일을 추가하세요.",
                    this);
                return;
            }

            _miniGameBgmSource ??= gameObject.AddComponent<AudioSource>();
            _miniGameBgmSource.clip = miniGameBgm;
            _miniGameBgmSource.loop = true;
            _miniGameBgmSource.playOnAwake = false;
            _miniGameBgmSource.spatialBlend = 0f;
            _miniGameBgmSource.volume = WordSentenceClickAudioSettings.BgmVolume;
            _miniGameBgmSource.Play();
        }

        private void StopMiniGameBgm()
        {
            if (_miniGameBgmSource != null)
            {
                _miniGameBgmSource.Stop();
            }
        }

        private void CancelMiniGameTransition()
        {
            if (_miniGameTransitionRoutine != null)
            {
                StopCoroutine(_miniGameTransitionRoutine);
                _miniGameTransitionRoutine = null;
            }

            if (_miniGameTransitionOverlay != null)
            {
                Destroy(_miniGameTransitionOverlay);
                _miniGameTransitionOverlay = null;
            }
        }

        private void HandleGameCompleted(string resultKey)
        {
            StopMiniGameBgm();

            if (_routeSuspendedByMiniGame && _routeGame != null)
            {
                CloseActiveMiniGame();
                _routeSuspendedByMiniGame = false;
                _routeGame.SetInputSuspended(false);
                _routeGame.ApplyMiniGameResult(resultKey);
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

        private void StartChapter2SelfieReportGameFromRoute()
        {
            var gameRoot = new GameObject("Route Chapter 2 Selfie Report Chat Game", typeof(RectTransform));
            var rect = gameRoot.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _momoTalkGame = gameRoot.AddComponent<MomoTalkChatGame>();
            _momoTalkGame.ConfigureChapter2SelfieReportChat();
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
            HideConfigMenu();
            CancelMiniGameTransition();
            StopMiniGameBgm();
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

        private void OnDestroy()
        {
            WordSentenceClickAudioSettings.Changed -= ApplyAudioSettings;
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
                   RectTransformUtility.RectangleContainsScreenPoint(button, clickPosition, null) &&
                   IsTopmostUiTarget(button, clickPosition);
        }

        private static bool IsTopmostUiTarget(RectTransform target, Vector2 screenPosition)
        {
            if (target == null || EventSystem.current == null)
            {
                return false;
            }

            var eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            UiRaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, UiRaycastResults);
            foreach (var result in UiRaycastResults)
            {
                if (result.gameObject == null)
                {
                    continue;
                }

                var hit = result.gameObject.transform;
                return hit == target || hit.IsChildOf(target);
            }

            return false;
        }
    }
}
