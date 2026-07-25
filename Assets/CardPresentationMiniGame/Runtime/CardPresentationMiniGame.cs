using System.Collections;
using System.Text;
using MyFirst3D.InteractiveNovel;
using UnityEngine;
using UnityEngine.UI;

namespace MyFirst3D.CardPresentation
{
    [AddComponentMenu("MyFirst3D/Mini Games/Card Presentation Mini Game")]
    [RequireComponent(typeof(RectTransform), typeof(AudioSource))]
    public sealed class CardPresentationMiniGame : MiniGameBehaviour
    {
        private const int CardCount = 5;
        private const int CardCopyFontSize = 21;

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
        private Text _resultTitle;
        private Text _resultMessage;
        private float _remainingTime;
        private bool _running;
        private Coroutine _introRoutine;
        private Coroutine _resultRoutine;
        private CardPresentationSoundEffects _soundEffects;

        private void Awake()
        {
            var audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            _soundEffects = new CardPresentationSoundEffects(audioSource, soundEffectsEnabled, soundEffectsVolume);
        }

        private void OnDestroy()
        {
            _soundEffects?.Dispose();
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
            if (!_running)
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
            var background = CardPresentationMiniGameUi.AddPanel("Background", _root, CardPresentationMiniGameUi.Background);
            CardPresentationMiniGameUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            AddBackgroundDecoration(background.transform);

            var board = CardPresentationMiniGameUi.AddPanel(
                "Presentation Board",
                _root,
                CardPresentationMiniGameUi.Card,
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

            BuildCards(board.transform);
            BuildFooter(board.transform);
            BuildResultOverlay(board.transform);
            BuildInstructionOverlay(_root);
        }

        private void BuildHeader(Transform parent)
        {
            var header = CardPresentationMiniGameUi.AddPanel("Header", parent, new Color(1f, 1f, 1f, 0.72f));
            CardPresentationMiniGameUi.Anchor(
                header.rectTransform,
                new Vector2(0f, 0.89f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero);

            var title = CardPresentationMiniGameUi.AddText(
                "Game Title",
                header.transform,
                "♥  게임 발표 구성",
                25,
                TextAnchor.MiddleLeft,
                CardPresentationMiniGameUi.Ink,
                FontStyle.Bold);
            CardPresentationMiniGameUi.Anchor(
                title.rectTransform,
                new Vector2(0.035f, 0.13f),
                new Vector2(0.31f, 0.87f),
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
                new Vector2(0.43f, 0.19f),
                new Vector2(0.57f, 0.86f),
                Vector2.zero,
                Vector2.zero);

            _timerText = CardPresentationMiniGameUi.AddText(
                "Timer",
                timerPill.transform,
                "00:30",
                31,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.MainPink,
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

                var cardBorder = CardPresentationMiniGameUi.AddPanel("Border", panel.transform, CardPresentationMiniGameUi.Border, true);
                CardPresentationMiniGameUi.Stretch(cardBorder.rectTransform, 0f, 0f, 0f, 0f);
                cardBorder.transform.SetAsFirstSibling();
                var fill = CardPresentationMiniGameUi.AddPanel("Fill", cardBorder.transform, CardPresentationMiniGameUi.Card, true);
                CardPresentationMiniGameUi.Stretch(fill.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);

                var title = CardPresentationMiniGameUi.AddText(
                    "Section Title",
                    panel.transform,
                    ColumnTitles[column],
                    28,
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

                var up = CreateArrowButton(panel.transform, "Previous Card", "▲", new Vector2(0f, 0.5f));
                var down = CreateArrowButton(panel.transform, "Next Card", "▼", new Vector2(0f, -0.5f));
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
            }
        }

        private static Button CreateArrowButton(Transform parent, string name, string symbol, Vector2 pivotDirection)
        {
            var button = CardPresentationMiniGameUi.AddButton(
                name,
                parent,
                symbol,
                24,
                CardPresentationMiniGameUi.SoftPink,
                CardPresentationMiniGameUi.Accent);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = pivotDirection.y > 0f ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(64f, 40f);
            rect.anchoredPosition = pivotDirection.y > 0f ? new Vector2(0f, -26f) : new Vector2(0f, 26f);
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
                Color.white);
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
            var dimmer = CardPresentationMiniGameUi.AddPanel(
                "Result Overlay",
                parent,
                new Color(0.22f, 0.10f, 0.16f, 0.30f));
            CardPresentationMiniGameUi.Stretch(dimmer.rectTransform, 0f, 0f, 0f, 0f);
            dimmer.raycastTarget = true;
            _resultOverlay = dimmer.gameObject;

            var panel = CardPresentationMiniGameUi.AddPanel("Result Card", dimmer.transform, CardPresentationMiniGameUi.Card, true, true);
            CardPresentationMiniGameUi.Center(panel.rectTransform, new Vector2(610f, 250f), Vector2.zero);

            _resultTitle = CardPresentationMiniGameUi.AddText(
                "Result Title",
                panel.transform,
                string.Empty,
                38,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Success,
                FontStyle.Bold);
            CardPresentationMiniGameUi.StretchHorizontalFromTop(_resultTitle.rectTransform, 34f, 34f, 42f, 76f);

            _resultMessage = CardPresentationMiniGameUi.AddText(
                "Result Message",
                panel.transform,
                string.Empty,
                21,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Muted);
            CardPresentationMiniGameUi.Stretch(_resultMessage.rectTransform, 42f, 42f, 118f, 38f);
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
                30,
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
                17,
                TextAnchor.MiddleCenter,
                CardPresentationMiniGameUi.Muted);
            CardPresentationMiniGameUi.Anchor(
                hint.rectTransform,
                new Vector2(0.08f, 0f),
                new Vector2(0.92f, 0.42f),
                Vector2.zero,
                Vector2.zero);
        }

        private IEnumerator ShowIntroductionThenStart()
        {
            _instructionOverlay.SetActive(true);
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
            _soundEffects?.PlayStart();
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
            if (!_running)
            {
                return;
            }

            if (_indices[0] == 0 && _indices[1] == 0 && _indices[2] == 0)
            {
                Finish(true);
                return;
            }

            _feedbackText.text = "맥락이 자연스럽지 않습니다. 각 카드를 다시 살펴보세요.";
            _feedbackText.color = CardPresentationMiniGameUi.Failure;
            _soundEffects?.PlayMismatch();
            StartCoroutine(BumpSubmitButton());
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
            _resultTitle.text = success ? "발표 구성 완료!" : "시간 종료";
            _resultTitle.color = success ? CardPresentationMiniGameUi.Success : CardPresentationMiniGameUi.Failure;
            _resultMessage.text = success
                ? "플레이어와 에코가 함께 싸우는 탑뷰 디펜스 게임이 완성되었습니다."
                : "30초 안에 완벽한 조합을 완성하지 못했습니다.";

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
            for (var i = _root.childCount - 1; i >= 0; i--)
            {
                Destroy(_root.GetChild(i).gameObject);
            }
        }

        private sealed class CardPresentationSoundEffects
        {
            private const int SampleRate = 44100;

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
                _source.spatialBlend = 0f;

                _start = CreateTone("CardGameStart", new[] { 523.25f, 659.25f }, 0.16f, 0.04f);
                _cardMove = CreateTone("CardGameMove", new[] { 659.25f }, 0.07f, 0.025f);
                _mismatch = CreateTone("CardGameMismatch", new[] { 311.13f, 220f }, 0.18f, 0.05f);
                _success = CreateTone("CardGameSuccess", new[] { 523.25f, 659.25f, 783.99f }, 0.38f, 0.06f);
                _timeout = CreateTone("CardGameTimeout", new[] { 196f, 146.83f }, 0.28f, 0.06f);
            }

            public void PlayStart() => Play(_start);
            public void PlayCardMove() => Play(_cardMove);
            public void PlayMismatch() => Play(_mismatch);
            public void PlaySuccess() => Play(_success);
            public void PlayTimeout() => Play(_timeout);

            public void Dispose()
            {
                DestroyClip(_start);
                DestroyClip(_cardMove);
                DestroyClip(_mismatch);
                DestroyClip(_success);
                DestroyClip(_timeout);
            }

            private void Play(AudioClip clip)
            {
                if (_enabled && _source != null && clip != null)
                {
                    _source.PlayOneShot(clip, _volume);
                }
            }

            private static AudioClip CreateTone(string name, float[] notes, float duration, float attack)
            {
                var sampleCount = Mathf.CeilToInt(duration * SampleRate);
                var samples = new float[sampleCount];
                var noteDuration = duration / notes.Length;
                for (var sample = 0; sample < sampleCount; sample++)
                {
                    var time = sample / (float)SampleRate;
                    var noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(time / noteDuration));
                    var localTime = time - noteIndex * noteDuration;
                    var remaining = noteDuration - localTime;
                    var envelope = Mathf.Min(1f, localTime / attack) * Mathf.Clamp01(remaining / 0.045f);
                    samples[sample] = Mathf.Sin(2f * Mathf.PI * notes[noteIndex] * localTime) * envelope * 0.45f;
                }

                var clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
                clip.SetData(samples, 0);
                return clip;
            }

            private static void DestroyClip(Object clip)
            {
                if (clip != null)
                {
                    Object.Destroy(clip);
                }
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
            public bool Animating;
        }
    }
}
