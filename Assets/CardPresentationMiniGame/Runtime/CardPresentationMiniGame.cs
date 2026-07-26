using System;
using System.Collections;
using System.IO;
using System.Text;
using MyFirst3D.InteractiveNovel;
using UnityEngine;
using UnityEngine.UI;
using MyFirst3D.WordSentenceClickPrototype;
using UnityEngine.Video;
using PhraseUi = MyFirst3D.WordSentenceClickPrototype.MiniGamePhraseUi;

namespace MyFirst3D.CardPresentation
{
    [AddComponentMenu("MyFirst3D/Mini Games/Card Presentation Mini Game")]
    [RequireComponent(typeof(RectTransform), typeof(AudioSource))]
    public sealed class CardPresentationMiniGame : MiniGameBehaviour
    {
        private const int CardCount = 5;
        private const int SectionTitleFontSize = 34;
        private const int CardCopyFontSize = 26;
        private const string MistakeVideoFileName = "\uC5D1_\uC790\uB9C9.mp4";
        private const float MistakeVideoPrepareTimeout = 2f;
        private const float MistakeVideoFallbackDuration = 1.1f;
        private const float MistakeVideoGap = 0.12f;

        private static readonly string[][] CardCopy =
        {
            new[]
            {
                "탑뷰 디펜스 게임",
                "1인칭 호텔 객실 정리 게임",
                "횡스크롤 심해 도예 게임",
                "쿼터뷰 공항 수하물 검사 게임",
                "앤티크 시계 수리 게임"
            },
            new[]
            {
                "이전 라운드의 플레이가 에코로 나타나 함께 싸운다",
                "피해를 받아야 채소가 자란다",
                "대화 선택지가 세탁실의 중력을 바꾼다",
                "지도를 닫으면 소지품이 노래한다",
                "움직임을 멈추면 적이 가구로 변한다"
            },
            new[]
            {
                "플레이어와 에코가 적의 공세를 함께 방어",
                "달빛 아래의 낚시",
                "사무실 잠입",
                "사막 카드 대결",
                "슈퍼마켓 카트 경주"
            }
        };

        private static readonly string[] ColumnTitles =
        {
            "게임 소개",
            "핵심 시스템",
            "플레이 영상"
        };

        [Header("Round")]
        [SerializeField, Min(1f)] private float timeLimit = 30f;
        [SerializeField, Range(2f, 5f)] private float introductionDuration = 3f;
        [SerializeField, Range(0.12f, 0.6f)] private float slideDuration = 0.28f;
        [SerializeField, Min(0f)] private float completionDelay = 1.1f;
        [SerializeField] private bool beginOnStart;

        [Header("Story result keys")]
        [SerializeField] private string successResultKey = "success";
        [SerializeField] private string failureResultKey = "failure";

        [Header("Sound effects")]
        [SerializeField] private bool soundEffectsEnabled = true;
        [SerializeField, Range(0f, 1f)] private float soundEffectsVolume = 0.35f;

        private readonly int[] _indices = { 1, 3, 4 };
        private readonly CardView[] _cards = new CardView[3];

        private RectTransform _root;
        private Text _timerText;
        private Text _feedbackText;
        private Button _submitButton;
        private GameObject _instructionOverlay;
        private CanvasGroup _instructionGroup;
        private CanvasGroup _instructionContentGroup;
        private RectTransform _instructionCard;
        private GameObject _resultOverlay;
        private Image _resultImage;
        private Text _resultTitle;
        private Text _resultMessage;
        private GameObject _mistakeVideoPlayerObject;
        private VideoPlayer _mistakeVideoPlayer;
        private AudioSource _mistakeVideoAudioSource;
        private RenderTexture _mistakeVideoTexture;
        private float _remainingTime;
        private bool _running;
        private bool _mistakeVideoPlaying;
        private bool _mistakeVideoEnded;
        private Coroutine _introRoutine;
        private Coroutine _resultRoutine;
        private Coroutine _mistakeVideoRoutine;
        private CardPresentationSoundEffects _soundEffects;

        private void Awake()
        {
            var audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            _soundEffects = new CardPresentationSoundEffects(audioSource, soundEffectsEnabled, soundEffectsVolume);
            _mistakeVideoAudioSource = gameObject.AddComponent<AudioSource>();
            ConfigureMistakeVideoAudio(_mistakeVideoAudioSource);
        }

        public void SetBeginOnStart(bool value)
        {
            beginOnStart = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BeginStandaloneDemos()
        {
            var miniGames = FindObjectsByType<CardPresentationMiniGame>(FindObjectsSortMode.None);
            for (var i = 0; i < miniGames.Length; i++)
            {
                if (miniGames[i].beginOnStart)
                {
                    miniGames[i].Begin();
                }
            }
        }

        protected override void OnBegin()
        {
            _running = false;

            if (_introRoutine != null)
            {
                StopCoroutine(_introRoutine);
                _introRoutine = null;
            }

            if (_resultRoutine != null)
            {
                StopCoroutine(_resultRoutine);
                _resultRoutine = null;
            }

            _root = GetComponent<RectTransform>();
            CardPresentationMiniGameUi.Stretch(_root, 0f, 0f, 0f, 0f);
            EnsureCanvasLayer();
            ClearChildren();
            BuildUi();

            _indices[0] = 1;
            _indices[1] = 3;
            _indices[2] = 4;
            for (var column = 0; column < _cards.Length; column++)
            {
                ReplaceCardContent(column, _indices[column]);
                UpdatePageIndicator(column);
            }

            _remainingTime = timeLimit;
            _resultOverlay.SetActive(false);
            _feedbackText.text = string.Empty;
            _feedbackText.color = CardPresentationMiniGameUi.Muted;
            UpdateTimer();
            SetControlsInteractable(false);
            _introRoutine = StartCoroutine(ShowIntroductionThenStart());
        }

        private void Update()
        {
            if (WordSentenceClickBootstrap.IsMiniGamePaused || !_running || _mistakeVideoPlaying)
            {
                return;
            }

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.unscaledDeltaTime);
            UpdateTimer();
            if (_remainingTime <= 0f)
            {
                Finish(false);
            }
        }

        private void EnsureCanvasLayer()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.overrideSorting = true;
            canvas.sortingOrder = 6000;
            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void BuildUi()
        {
            var background = CardPresentationMiniGameUi.AddTitleBackground("Background", _root);
            CardPresentationMiniGameUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            AddBackgroundDecoration(background.transform);

            var board = CardPresentationMiniGameUi.AddPanel(
                "Presentation Board",
                _root,
                new Color(CardPresentationMiniGameUi.Card.r, CardPresentationMiniGameUi.Card.g, CardPresentationMiniGameUi.Card.b, 0.94f),
                true,
                true);
            CardPresentationMiniGameUi.Anchor(
                board.rectTransform,
                new Vector2(0.035f, 0.05f),
                new Vector2(0.965f, 0.95f),
                Vector2.zero,
                Vector2.zero);

            var border = CardPresentationMiniGameUi.AddPanel("Board Border", board.transform, CardPresentationMiniGameUi.Border, true);
            CardPresentationMiniGameUi.Stretch(border.rectTransform, 0f, 0f, 0f, 0f);
            border.transform.SetAsFirstSibling();
            var boardFill = CardPresentationMiniGameUi.AddPanel("Board Fill", border.transform, CardPresentationMiniGameUi.Card, true);
            CardPresentationMiniGameUi.Stretch(boardFill.rectTransform, 2f, 2f, 2f, 2f);

            BuildHeader(board.transform);

            BuildMistakeVideoOverlay(_root);
            BuildCards(board.transform);
            BuildFooter(board.transform);
            BuildResultOverlay(board.transform);
            BuildInstructionOverlay(_root);
        }

        private void BuildHeader(Transform parent)
        {
            var header = CardPresentationMiniGameUi.AddPanel("Header", parent, new Color(1f, 1f, 1f, 0f));
            CardPresentationMiniGameUi.Anchor(
                header.rectTransform,
                new Vector2(0f, 0.89f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero);

            var title = CardPresentationMiniGameUi.AddLogoText(
                "Game Title",
                header.transform,
                "게임 발표 구성",
                44,
                TextAnchor.MiddleCenter);
            CardPresentationMiniGameUi.Anchor(
                title.rectTransform,
                new Vector2(0.27f, 0.08f),
                new Vector2(0.73f, 0.92f),
                Vector2.zero,
                Vector2.zero);

            var timerPill = CardPresentationMiniGameUi.AddPanel(
                "Timer Pill",
                header.transform,
                CardPresentationMiniGameUi.SoftPink,
                true,
                true);
            CardPresentationMiniGameUi.Anchor(
                timerPill.rectTransform,
                new Vector2(0.82f, 0.19f),
                new Vector2(0.965f, 0.86f),
                Vector2.zero,
                Vector2.zero);

            _timerText = CardPresentationMiniGameUi.AddText(
                "Timer",
                timerPill.transform,
                "00:30",
                31,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.LogoOutline,
                FontStyle.Bold);
            CardPresentationMiniGameUi.Stretch(_timerText.rectTransform, 10f, 10f, 4f, 4f);

            var headerLine = CardPresentationMiniGameUi.AddPanel("Header Divider", header.transform, CardPresentationMiniGameUi.Border);
            CardPresentationMiniGameUi.StretchHorizontalFromBottom(headerLine.rectTransform, 0f, 0f, 0f, 1.5f);
        }

        private void BuildCards(Transform parent)
        {
            var minX = new[] { 0.055f, 0.365f, 0.675f };
            var maxX = new[] { 0.325f, 0.635f, 0.945f };

            for (var column = 0; column < _cards.Length; column++)
            {
                var panel = CardPresentationMiniGameUi.AddPanel(
                    ColumnTitles[column] + " Card",
                    parent,
                    CardPresentationMiniGameUi.Card,
                    true,
                    true);
                CardPresentationMiniGameUi.Anchor(
                    panel.rectTransform,
                    new Vector2(minX[column], 0.20f),
                    new Vector2(maxX[column], 0.86f),
                    Vector2.zero,
                    Vector2.zero);

                var cardBorder = CardPresentationMiniGameUi.AddRoundedBorder("Border", panel.transform, CardPresentationMiniGameUi.Border);
                CardPresentationMiniGameUi.Stretch(cardBorder.rectTransform, 0f, 0f, 0f, 0f);

                var title = CardPresentationMiniGameUi.AddText(
                    "Section Title",
                    panel.transform,
                    ColumnTitles[column],
                    SectionTitleFontSize,
                    TextAnchor.MiddleCenter,
                    CardPresentationMiniGameUi.Ink,
                    FontStyle.Bold);
                CardPresentationMiniGameUi.StretchHorizontalFromTop(title.rectTransform, 24f, 24f, 42f, 58f);
                title.resizeTextForBestFit = false;

                var viewport = CardPresentationMiniGameUi.AddPanel(
                    "Sliding Viewport",
                    panel.transform,
                    new Color(1f, 1f, 1f, 0f));
                CardPresentationMiniGameUi.Stretch(viewport.rectTransform, 22f, 22f, 112f, 92f);
                viewport.gameObject.AddComponent<RectMask2D>();

                var page = CardPresentationMiniGameUi.AddText(
                    "Page Indicator",
                    panel.transform,
                    string.Empty,
                    16,
                    TextAnchor.MiddleCenter,
                    CardPresentationMiniGameUi.Muted);
                CardPresentationMiniGameUi.StretchHorizontalFromBottom(page.rectTransform, 16f, 16f, 56f, 24f);

                var up = CreateArrowButton(panel.transform, "Previous Card", new Vector2(0f, 0.5f));
                var down = CreateArrowButton(panel.transform, "Next Card", new Vector2(0f, -0.5f));
                var capturedColumn = column;
                up.onClick.AddListener(() => ChangeCard(capturedColumn, -1));
                down.onClick.AddListener(() => ChangeCard(capturedColumn, 1));

                _cards[column] = new CardView
                {
                    Panel = panel.rectTransform,
                    Viewport = viewport.rectTransform,
                    Page = page,
                    Up = up,
                    Down = down
                };
                BuildCardMistakeVideoOverlay(_cards[column]);
            }
        }

        private void BuildCardMistakeVideoOverlay(CardView card)
        {
            var overlay = new GameObject("Mistake Video Overlay", typeof(RectTransform), typeof(RawImage));
            overlay.transform.SetParent(card.Viewport, false);
            var overlayRect = overlay.GetComponent<RectTransform>();
            CardPresentationMiniGameUi.Anchor(
                overlayRect,
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.68f),
                Vector2.zero,
                Vector2.zero);

            var image = overlay.GetComponent<RawImage>();
            image.texture = _mistakeVideoTexture;
            image.color = Color.white;
            image.raycastTarget = true;

            card.MistakeVideoOverlay = overlay;
            card.MistakeVideoImage = image;
            overlay.SetActive(false);
        }

        private static Button CreateArrowButton(Transform parent, string name, Vector2 pivotDirection)
        {
            var hitArea = CardPresentationMiniGameUi.AddPanel(name, parent, new Color(1f, 1f, 1f, 0f));
            hitArea.raycastTarget = true;
            var button = hitArea.gameObject.AddComponent<Button>();
            var arrow = CardPresentationMiniGameUi.AddPanel(name + " Arrow", hitArea.transform, Color.white);
            arrow.sprite = CardPresentationMiniGameUi.ArrowSprite;
            arrow.type = Image.Type.Simple;
            arrow.preserveAspect = true;
            CardPresentationMiniGameUi.Stretch(arrow.rectTransform, 7f, 7f, 4f, 4f);
            if (pivotDirection.y < 0f)
            {
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
            button.targetGraphic = arrow;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = CardPresentationMiniGameUi.SoftPink;
            colors.pressedColor = CardPresentationMiniGameUi.MainPink;
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            var rect = hitArea.rectTransform;
            rect.anchorMin = pivotDirection.y > 0f ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(72f, 48f);
            rect.anchoredPosition = pivotDirection.y > 0f ? new Vector2(0f, -28f) : new Vector2(0f, 28f);
            return button;
        }

        private void BuildFooter(Transform parent)
        {
            _submitButton = CardPresentationMiniGameUi.AddButton(
                "Submit Combination",
                parent,
                "이 조합으로 결정",
                27,
                CardPresentationMiniGameUi.Button,
                CardPresentationMiniGameUi.Ink);
            CardPresentationMiniGameUi.Anchor(
                _submitButton.GetComponent<RectTransform>(),
                new Vector2(0.34f, 0.075f),
                new Vector2(0.66f, 0.155f),
                Vector2.zero,
                Vector2.zero);
            _submitButton.onClick.AddListener(SubmitCombination);

            _feedbackText = CardPresentationMiniGameUi.AddText(
                "Feedback",
                parent,
                string.Empty,
                17,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Muted);
            CardPresentationMiniGameUi.Anchor(
                _feedbackText.rectTransform,
                new Vector2(0.18f, 0.015f),
                new Vector2(0.82f, 0.067f),
                Vector2.zero,
                Vector2.zero);
        }

        private void BuildResultOverlay(Transform parent)
        {
            _resultOverlay = PhraseUi.AddResultOverlay(parent, out _resultImage);
        }

        private void BuildInstructionOverlay(Transform parent)
        {
            var dimmer = CardPresentationMiniGameUi.AddPanel(
                "Game Introduction Overlay",
                parent,
                new Color(0.22f, 0.12f, 0.18f, 0.12f));
            CardPresentationMiniGameUi.Stretch(dimmer.rectTransform, 0f, 0f, 0f, 0f);
            dimmer.raycastTarget = true;
            _instructionOverlay = dimmer.gameObject;
            _instructionGroup = dimmer.gameObject.AddComponent<CanvasGroup>();
            _instructionGroup.alpha = 1f;
            _instructionGroup.blocksRaycasts = true;

            var card = CardPresentationMiniGameUi.AddPanel(
                "Game Introduction Card",
                dimmer.transform,
                CardPresentationMiniGameUi.Card,
                true,
                true);
            _instructionCard = card.rectTransform;
            CardPresentationMiniGameUi.Center(_instructionCard, new Vector2(1120f, 250f), Vector2.zero);

            var content = CardPresentationMiniGameUi.AddRect("Introduction Text Content", card.transform);
            CardPresentationMiniGameUi.Stretch(content, 70f, 70f, 30f, 30f);
            _instructionContentGroup = content.gameObject.AddComponent<CanvasGroup>();
            _instructionContentGroup.alpha = 0f;

            var title = CardPresentationMiniGameUi.AddText(
                "Introduction Copy",
                content,
                "제한시간 안에 세 장의 맥락이 이어지는 발표 화면을 완성하세요",
                38,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Ink,
                FontStyle.Bold);
            CardPresentationMiniGameUi.Anchor(
                title.rectTransform,
                new Vector2(0f, 0.40f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero);

            var hint = CardPresentationMiniGameUi.AddText(
                "Introduction Hint Copy",
                content,
                "Tip. 지금까지의 대화를 떠올려보세요!",
                22,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Muted);
            CardPresentationMiniGameUi.Anchor(
                hint.rectTransform,
                new Vector2(0.08f, 0f),
                new Vector2(0.92f, 0.42f),
                Vector2.zero,
                Vector2.zero);
        }

        private void BuildMistakeVideoOverlay(Transform parent)
        {
            ReleaseMistakeVideo();

            _mistakeVideoTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32)
            {
                name = "CardPresentationMistakeVideoTexture"
            };

            _mistakeVideoPlayerObject = new GameObject("Mistake Video Player");
            _mistakeVideoPlayerObject.transform.SetParent(parent, false);
            _mistakeVideoPlayer = _mistakeVideoPlayerObject.AddComponent<VideoPlayer>();
            _mistakeVideoPlayer.playOnAwake = false;
            _mistakeVideoPlayer.waitForFirstFrame = true;
            _mistakeVideoPlayer.isLooping = false;
            _mistakeVideoPlayer.source = VideoSource.Url;
            _mistakeVideoPlayer.url = GetMistakeVideoUrl();
            _mistakeVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _mistakeVideoPlayer.targetTexture = _mistakeVideoTexture;
            _mistakeVideoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _mistakeVideoPlayer.controlledAudioTrackCount = 1;
            _mistakeVideoPlayer.EnableAudioTrack(0, true);
            _mistakeVideoPlayer.SetTargetAudioSource(0, _mistakeVideoAudioSource);
            _mistakeVideoPlayer.loopPointReached += HandleMistakeVideoEnded;
        }

        private static void ConfigureMistakeVideoAudio(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassEffects = true;
            source.bypassListenerEffects = true;
            source.bypassReverbZones = true;
            WordSentenceClickAudioSettings.RegisterSfxSource(source);
        }

        private static string GetMistakeVideoUrl()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "video", MistakeVideoFileName));
            return new Uri(path).AbsoluteUri;
        }

        private IEnumerator ShowIntroductionThenStart()
        {
            _instructionOverlay.SetActive(true);
            _soundEffects?.PlayStart();
            _instructionGroup.alpha = 1f;
            _instructionContentGroup.alpha = 0f;
            _instructionCard.localScale = Vector3.one;

            const float slideIn = 0.55f;
            const float textIn = 0.25f;
            const float textOut = 0.18f;
            const float slideOut = 0.55f;
            var hold = Mathf.Max(0f, introductionDuration - slideIn - textIn - textOut - slideOut);
            var travel = Mathf.Max(1400f, _root.rect.width * 0.85f);
            var startPosition = new Vector2(-travel, 0f);
            var exitPosition = new Vector2(travel, 0f);
            _instructionCard.anchoredPosition = startPosition;

            var elapsed = 0f;
            while (elapsed < slideIn)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = EaseOutCubic(elapsed / slideIn);
                _instructionCard.anchoredPosition = Vector2.LerpUnclamped(startPosition, Vector2.zero, progress);
                yield return null;
            }

            _instructionCard.anchoredPosition = Vector2.zero;
            elapsed = 0f;
            while (elapsed < textIn)
            {
                elapsed += Time.unscaledDeltaTime;
                _instructionContentGroup.alpha = Smooth01(elapsed / textIn);
                yield return null;
            }

            _instructionContentGroup.alpha = 1f;

            if (hold > 0f)
            {
                yield return new WaitForSecondsRealtime(hold);
            }

            elapsed = 0f;
            while (elapsed < textOut)
            {
                elapsed += Time.unscaledDeltaTime;
                _instructionContentGroup.alpha = 1f - Smooth01(elapsed / textOut);
                yield return null;
            }

            _instructionContentGroup.alpha = 0f;
            elapsed = 0f;
            while (elapsed < slideOut)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = EaseInCubic(elapsed / slideOut);
                _instructionCard.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, exitPosition, progress);
                yield return null;
            }

            _instructionOverlay.SetActive(false);
            _instructionGroup.blocksRaycasts = false;
            _introRoutine = null;
            _feedbackText.text = "세 장의 맥락이 자연스럽게 이어지도록 맞춰보세요";
            SetControlsInteractable(true);
            _running = true;
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float EaseOutCubic(float value)
        {
            value = Mathf.Clamp01(value);
            return 1f - Mathf.Pow(1f - value, 3f);
        }

        private static float EaseInCubic(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * value;
        }

        private void SetControlsInteractable(bool interactable)
        {
            if (_submitButton != null)
            {
                _submitButton.interactable = interactable;
            }

            for (var i = 0; i < _cards.Length; i++)
            {
                if (_cards[i] == null)
                {
                    continue;
                }

                _cards[i].Up.interactable = interactable;
                _cards[i].Down.interactable = interactable;
            }
        }

        private static void AddBackgroundDecoration(Transform parent)
        {
            var top = CardPresentationMiniGameUi.AddCircle(
                "Top Blush Decoration",
                parent,
                new Color(CardPresentationMiniGameUi.SoftPink.r, CardPresentationMiniGameUi.SoftPink.g, CardPresentationMiniGameUi.SoftPink.b, 0.65f));
            CardPresentationMiniGameUi.Anchor(
                top.rectTransform,
                new Vector2(0.78f, 0.72f),
                new Vector2(1.09f, 1.23f),
                Vector2.zero,
                Vector2.zero);

            var bottom = CardPresentationMiniGameUi.AddCircle(
                "Bottom Blush Decoration",
                parent,
                new Color(CardPresentationMiniGameUi.SoftPink.r, CardPresentationMiniGameUi.SoftPink.g, CardPresentationMiniGameUi.SoftPink.b, 0.55f));
            CardPresentationMiniGameUi.Anchor(
                bottom.rectTransform,
                new Vector2(-0.11f, -0.18f),
                new Vector2(0.18f, 0.26f),
                Vector2.zero,
                Vector2.zero);
        }

        private void ChangeCard(int column, int direction)
        {
            if (!_running || column < 0 || column >= _cards.Length || _cards[column].Animating)
            {
                return;
            }

            var nextIndex = (_indices[column] + direction + CardCount) % CardCount;
            _soundEffects?.PlayCardMove();
            StartCoroutine(SlideCard(column, nextIndex, direction));
        }

        private IEnumerator SlideCard(int column, int nextIndex, int direction)
        {
            var card = _cards[column];
            card.Animating = true;
            card.Up.interactable = false;
            card.Down.interactable = false;

            var current = card.Content;
            var incoming = CreateCardContent(column, nextIndex);
            var height = Mathf.Max(360f, card.Viewport.rect.height);
            var incomingStart = new Vector2(0f, direction > 0 ? -height : height);
            var currentEnd = new Vector2(0f, direction > 0 ? height : -height);
            incoming.anchoredPosition = incomingStart;

            var elapsed = 0f;
            while (elapsed < slideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsed / slideDuration);
                var eased = 1f - Mathf.Pow(1f - progress, 3f);
                if (current != null)
                {
                    current.anchoredPosition = Vector2.Lerp(Vector2.zero, currentEnd, eased);
                }

                incoming.anchoredPosition = Vector2.Lerp(incomingStart, Vector2.zero, eased);
                yield return null;
            }

            if (current != null)
            {
                Destroy(current.gameObject);
            }

            incoming.anchoredPosition = Vector2.zero;
            card.Content = incoming;
            card.Animating = false;
            card.Up.interactable = true;
            card.Down.interactable = true;
            _indices[column] = nextIndex;
            UpdatePageIndicator(column);
            _feedbackText.text = "세 장의 맥락이 자연스럽게 이어지도록 맞춰보세요";
            _feedbackText.color = CardPresentationMiniGameUi.Muted;
        }

        private void ReplaceCardContent(int column, int index)
        {
            var card = _cards[column];
            if (card.Content != null)
            {
                Destroy(card.Content.gameObject);
            }

            card.Content = CreateCardContent(column, index);
        }

        private RectTransform CreateCardContent(int column, int index)
        {
            var content = CardPresentationMiniGameUi.AddRect("Card Content " + (index + 1), _cards[column].Viewport);
            CardPresentationMiniGameUi.Stretch(content, 0f, 0f, 0f, 0f);

            switch (column)
            {
                case 0:
                    BuildIntroductionContent(content, index);
                    break;
                case 1:
                    BuildSystemContent(content, index);
                    break;
                default:
                    BuildVideoContent(content, index);
                    break;
            }

            return content;
        }

        private static void BuildIntroductionContent(RectTransform content, int index)
        {
            AddCardCopy(content, "Introduction Copy", CardCopy[0][index]);

            var artPanel = CardPresentationMiniGameUi.AddPanel(
                "Introduction Pixel Art Frame",
                content,
                CardPresentationMiniGameUi.SoftPink,
                true);
            CardPresentationMiniGameUi.Anchor(
                artPanel.rectTransform,
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.68f),
                Vector2.zero,
                Vector2.zero);
            artPanel.gameObject.AddComponent<RectMask2D>();
            var art = CardPresentationMiniGameUi.AddPixelStripImage(
                "Introduction Pixel Art",
                artPanel.transform,
                Resources.Load<Texture2D>("PixelCards/introduction-strip"),
                index);
            CardPresentationMiniGameUi.Stretch(art.rectTransform, 3f, 3f, 3f, 3f);
        }

        private static void BuildSystemContent(RectTransform content, int index)
        {
            AddCardCopy(content, "System Copy", CardCopy[1][index]);

            var diagram = CardPresentationMiniGameUi.AddPanel("System Pixel Art Frame", content, CardPresentationMiniGameUi.SoftPink, true);
            CardPresentationMiniGameUi.Anchor(
                diagram.rectTransform,
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.68f),
                Vector2.zero,
                Vector2.zero);
            diagram.gameObject.AddComponent<RectMask2D>();
            var art = CardPresentationMiniGameUi.AddPixelStripImage(
                "System Pixel Art",
                diagram.transform,
                Resources.Load<Texture2D>("PixelCards/system-strip"),
                index);
            CardPresentationMiniGameUi.Stretch(art.rectTransform, 3f, 3f, 3f, 3f);
        }

        private static void BuildVideoContent(RectTransform content, int index)
        {
            AddCardCopy(content, "Video Caption", CardCopy[2][index]);

            var previewRoot = CardPresentationMiniGameUi.AddRect("Loop Preview", content);
            CardPresentationMiniGameUi.Anchor(
                previewRoot,
                new Vector2(0.04f, 0.04f),
                new Vector2(0.96f, 0.68f),
                Vector2.zero,
                Vector2.zero);
            previewRoot.gameObject.AddComponent<CardPresentationLoopPreview>().Configure(index);
        }

        private static void AddCardCopy(Transform parent, string name, string value)
        {
            var text = CardPresentationMiniGameUi.AddText(
                name,
                parent,
                value,
                CardCopyFontSize,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Ink,
                FontStyle.Bold);
            text.resizeTextForBestFit = false;
            CardPresentationMiniGameUi.Anchor(
                text.rectTransform,
                new Vector2(0.06f, 0.72f),
                new Vector2(0.94f, 0.98f),
                Vector2.zero,
                Vector2.zero);
        }

        private void UpdatePageIndicator(int column)
        {
            var dots = new StringBuilder();
            for (var i = 0; i < CardCount; i++)
            {
                if (i > 0)
                {
                    dots.Append(' ');
                }

                dots.Append(i == _indices[column]
                    ? "<color=#E6336D>●</color>"
                    : "<color=#E9CEDA>○</color>");
            }

            _cards[column].Page.text = dots.ToString();
        }

        private void UpdateTimer()
        {
            if (_timerText == null)
            {
                return;
            }

            var seconds = Mathf.CeilToInt(_remainingTime);
            _timerText.text = "00:" + seconds.ToString("00");
            _timerText.color = seconds <= 10
                ? CardPresentationMiniGameUi.Failure
                : CardPresentationMiniGameUi.Accent;
        }

        private void SubmitCombination()
        {
            if (!_running || _mistakeVideoPlaying)
            {
                return;
            }

            var wrongColumns = GetWrongColumns(out var wrongCount);
            if (wrongCount <= 0)
            {
                Finish(true);
                return;
            }

            _feedbackText.text = "맥락이 자연스럽지 않습니다. 각 카드를 다시 살펴보세요.";
            _feedbackText.color = CardPresentationMiniGameUi.Failure;
            StartCoroutine(BumpSubmitButton());
            _mistakeVideoRoutine = StartCoroutine(PlayMistakeVideoSequence(wrongColumns));
        }

        private bool[] GetWrongColumns(out int wrongCount)
        {
            var wrongColumns = new bool[_indices.Length];
            wrongCount = 0;
            for (var i = 0; i < _indices.Length; i++)
            {
                if (_indices[i] != 0)
                {
                    wrongColumns[i] = true;
                    wrongCount++;
                }
            }

            return wrongColumns;
        }

        private IEnumerator PlayMistakeVideoSequence(bool[] wrongColumns)
        {
            _mistakeVideoPlaying = true;
            SetControlsInteractable(false);
            SetMistakeVideoOverlays(wrongColumns, true);

            yield return PlayMistakeVideoOnce();
            HideMistakeVideoOverlays();

            _mistakeVideoPlaying = false;
            _mistakeVideoRoutine = null;

            if (_running)
            {
                SetControlsInteractable(true);
            }
        }

        private void SetMistakeVideoOverlays(bool[] wrongColumns, bool active)
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                if (card?.MistakeVideoOverlay == null)
                {
                    continue;
                }

                var shouldShow = active && wrongColumns != null && i < wrongColumns.Length && wrongColumns[i];
                card.MistakeVideoOverlay.SetActive(shouldShow);
                if (shouldShow)
                {
                    card.MistakeVideoOverlay.transform.SetAsLastSibling();
                }
            }
        }

        private void HideMistakeVideoOverlays()
        {
            for (var i = 0; i < _cards.Length; i++)
            {
                if (_cards[i]?.MistakeVideoOverlay != null)
                {
                    _cards[i].MistakeVideoOverlay.SetActive(false);
                }
            }
        }

        private IEnumerator PlayMistakeVideoOnce()
        {
            if (_mistakeVideoPlayer == null)
            {
                yield return new WaitForSecondsRealtime(MistakeVideoFallbackDuration);
                yield break;
            }

            _mistakeVideoEnded = false;

            _mistakeVideoPlayer.Stop();
            _mistakeVideoPlayer.time = 0d;
            _mistakeVideoPlayer.Prepare();

            var elapsed = 0f;
            while (!_mistakeVideoPlayer.isPrepared && elapsed < MistakeVideoPrepareTimeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (_mistakeVideoPlayer.isPrepared)
            {
                _mistakeVideoPlayer.Play();
                elapsed = 0f;
                var fallbackDuration = _mistakeVideoPlayer.length > 0d
                    ? (float)_mistakeVideoPlayer.length + 0.35f
                    : MistakeVideoFallbackDuration;

                while (!_mistakeVideoEnded && elapsed < fallbackDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                _mistakeVideoPlayer.Stop();
            }
            else
            {
                yield return new WaitForSecondsRealtime(MistakeVideoFallbackDuration);
            }

            yield return new WaitForSecondsRealtime(MistakeVideoGap);
        }

        private void HandleMistakeVideoEnded(VideoPlayer source)
        {
            _mistakeVideoEnded = true;
        }

        private IEnumerator BumpSubmitButton()
        {
            var rect = _submitButton.GetComponent<RectTransform>();
            var origin = rect.anchoredPosition;
            const float duration = 0.25f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var strength = 1f - Mathf.Clamp01(elapsed / duration);
                rect.anchoredPosition = origin + Vector2.right * (Mathf.Sin(elapsed * 70f) * 10f * strength);
                yield return null;
            }

            rect.anchoredPosition = origin;
        }

        private void Finish(bool success)
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            _mistakeVideoPlaying = false;
            if (_mistakeVideoRoutine != null)
            {
                StopCoroutine(_mistakeVideoRoutine);
                _mistakeVideoRoutine = null;
            }

            HideMistakeVideoOverlays();

            SetControlsInteractable(false);

            if (success)
            {
                _soundEffects?.PlaySuccess();
            }
            else
            {
                _soundEffects?.PlayTimeout();
            }

            _resultOverlay.SetActive(true);
            PhraseUi.SetResult(_resultImage, success);

            _resultRoutine = StartCoroutine(CompleteAfterDelay(success ? successResultKey : failureResultKey));
        }

        private IEnumerator CompleteAfterDelay(string resultKey)
        {
            if (completionDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(completionDelay);
            }

            _resultRoutine = null;
            Complete(resultKey);
        }

        private void ClearChildren()
        {
            ReleaseMistakeVideo();

            for (var i = _root.childCount - 1; i >= 0; i--)
            {
                Destroy(_root.GetChild(i).gameObject);
            }
        }

        private void ReleaseMistakeVideo()
        {
            if (_mistakeVideoRoutine != null)
            {
                StopCoroutine(_mistakeVideoRoutine);
                _mistakeVideoRoutine = null;
            }

            if (_mistakeVideoPlayer != null)
            {
                _mistakeVideoPlayer.loopPointReached -= HandleMistakeVideoEnded;
                _mistakeVideoPlayer.Stop();
                _mistakeVideoPlayer.targetTexture = null;
            }

            HideMistakeVideoOverlays();
            for (var i = 0; i < _cards.Length; i++)
            {
                if (_cards[i]?.MistakeVideoImage != null)
                {
                    _cards[i].MistakeVideoImage.texture = null;
                    _cards[i].MistakeVideoImage = null;
                }

                if (_cards[i] != null)
                {
                    _cards[i].MistakeVideoOverlay = null;
                }
            }

            if (_mistakeVideoTexture != null)
            {
                _mistakeVideoTexture.Release();
                Destroy(_mistakeVideoTexture);
                _mistakeVideoTexture = null;
            }

            _mistakeVideoPlayerObject = null;
            _mistakeVideoPlayer = null;
            _mistakeVideoPlaying = false;
            _mistakeVideoEnded = false;
        }

        private sealed class CardPresentationSoundEffects
        {
            private const string ResourcePath = "SoundEffects/";

            private readonly AudioSource _source;
            private readonly bool _enabled;
            private readonly float _volume;
            private readonly AudioClip _start;
            private readonly AudioClip _cardMove;
            private readonly AudioClip _mismatch;
            private readonly AudioClip _success;
            private readonly AudioClip _timeout;

            public CardPresentationSoundEffects(AudioSource source, bool enabled, float volume)
            {
                _enabled = enabled;
                _volume = volume;
                _source = source;
                _source.playOnAwake = false;
                _source.loop = false;
                _source.pitch = 1f;
                _source.volume = 1f;
                _source.spatialBlend = 0f;
                _source.dopplerLevel = 0f;
                _source.bypassEffects = true;
                _source.bypassListenerEffects = true;
                _source.bypassReverbZones = true;
                WordSentenceClickAudioSettings.RegisterSfxSource(_source);

                _start = LoadClip("CleanCuteV4_Start");
                _cardMove = LoadClip("CleanCuteV4_CardMove");
                _mismatch = LoadClip("CleanCuteV4_Mismatch");
                _success = LoadClip("CleanCuteV4_Success");
                _timeout = LoadClip("CleanCuteV4_Timeout");
            }

            public void PlayStart() => Play(_start);
            public void PlayCardMove() => Play(_cardMove);
            public void PlayMismatch() => Play(_mismatch);
            public void PlaySuccess() => Play(_success);
            public void PlayTimeout() => Play(_timeout);

            private void Play(AudioClip clip)
            {
                if (_enabled && _source != null && clip != null)
                {
                    _source.PlayOneShot(clip, _volume);
                }
            }

            private static AudioClip LoadClip(string clipName)
            {
                var clip = Resources.Load<AudioClip>(ResourcePath + clipName);
                if (clip == null)
                {
                    Debug.LogWarning($"Mini game sound effect not found: {clipName}");
                }

                return clip;
            }
        }

        private sealed class CardView
        {
            public RectTransform Panel;
            public RectTransform Viewport;
            public RectTransform Content;
            public Text Page;
            public Button Up;
            public Button Down;
            public GameObject MistakeVideoOverlay;
            public RawImage MistakeVideoImage;
            public bool Animating;
        }
    }
}
