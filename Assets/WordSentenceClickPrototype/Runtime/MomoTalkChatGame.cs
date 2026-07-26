using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Momo Talk Chat Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MomoTalkChatGame : MonoBehaviour
    {
        private const float PhoneFrameWidth = 500f;
        private const float PhoneFrameHeight = 1030f;
        private const float PhoneScreenWidth = 500f;
        private const float PhoneScreenHeight = 1030f;
        private const float ChatHeaderHeight = 150f;
        private const float ChatInputHeight = 108f;
        private const float MessageAreaTop = 224f;
        private const float MessageAreaBottom = ChatInputHeight + 14f;
        private const float MessageInitialTop = 18f;
        private const float MessageViewportHeight = PhoneScreenHeight - MessageAreaTop - MessageAreaBottom;
        private const float MessageBubbleMaxWidth = 344f;
        private const float IncomingBubbleX = 88f;
        private const float OutgoingBubbleRightX = -48f;
        private const float InputViewportWidth = 248f;
        private const float BackspaceInitialRepeatDelay = 0.32f;
        private const float BackspaceRepeatInterval = 0.045f;
        private const float HangulInitialRepeatDelay = 0.34f;
        private const float HangulRepeatInterval = 0.075f;
        private const float SimpleReplyDelaySeconds = 1f;
        private const float FavoriteGamePassScore = 7f;
        private const float RouteChatPassAverageScore = 5f;
        private const float MouseWheelScrollPixels = 180f;
        private const int SubmitInputSettleFrames = 2;
        private const string Chapter2SituationReportPhotoResourcePath = "WordSentenceClickPrototype/Chapter2SituationReportPhoto";
        private const string InputPlaceholder = "\uBA54\uC2DC\uC9C0\uB97C \uC785\uB825\uD574\uC8FC\uC138\uC694.";
        private const string TotalScorePrefsKey = "MomoTalkChat.TotalScore";
        private const string ReplyCountPrefsKey = "MomoTalkChat.ReplyCount";
        private const string LastSavedAtPrefsKey = "MomoTalkChat.LastSavedAt";

        [Header("Gemini Chat API")]
        [SerializeField] private string editorChatEndpointUrl = "http://localhost:3000/api/momo-talk";
        [SerializeField] private string productionChatEndpointUrl = "https://myfirst3d-voice-score.onrender.com/api/momo-talk";
        [SerializeField] private bool useProductionEndpointInEditor = true;
        [SerializeField] private int chatApiTimeoutSeconds = 40;
        [SerializeField] private string playerName = "\uD604\uBE48";
        [SerializeField] private int chatTurnLimit = 10;
        [TextArea(4, 10)]
        [SerializeField] private string conversationPrompt =
            "가은은 이전 대화에서 나온 말, 감정, 약속, 농담을 기억하고 다음 답장에 자연스럽게 반영한다. " +
            "방금 메시지만 평가하지 말고 전체 대화 흐름을 보고, 사람이 카톡하듯 짧게 반응한 뒤 필요하면 한 가지 질문을 덧붙인다. " +
            "현빈이 했던 말을 반복해서 설명하지 말고, 기억하고 있다는 느낌이 나게 이어서 말한다.";

        private static readonly Color TalkPink = new Color(0.96f, 0.36f, 0.6f, 1f);
        private static readonly Color TalkPinkDark = new Color(0.88f, 0.2f, 0.47f, 1f);
        private static readonly Color TalkPaper = new Color(1f, 0.97f, 0.99f, 1f);
        private static readonly Color ChatBackground = new Color(1f, 0.9f, 0.94f, 1f);
        private static readonly Color TextDark = new Color(0.22f, 0.2f, 0.22f, 1f);
        private static readonly Color TextSoft = new Color(0.58f, 0.52f, 0.58f, 1f);
        private static Sprite _backIconSprite;
        private static Sprite _friendIconSprite;
        private static Sprite _searchIconSprite;
        private static Sprite _callIconSprite;
        private static Sprite _menuIconSprite;
        private static Sprite _homePhoneSprite;
        private static Sprite _chatPhoneSprite;
        private static Sprite _chatPhoneMinyongSprite;
        private static Sprite _chapter2SituationReportPhotoSprite;
        private static Font _chatTextFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGeneratedSpriteCache()
        {
            _backIconSprite = null;
            _friendIconSprite = null;
            _searchIconSprite = null;
            _callIconSprite = null;
            _menuIconSprite = null;
            _homePhoneSprite = null;
            _chatPhoneSprite = null;
            _chatPhoneMinyongSprite = null;
            _chapter2SituationReportPhotoSprite = null;
        }

        private readonly List<char> _pendingCharacters = new List<char>();
        private readonly List<Image> _typingDots = new List<Image>();
        private readonly List<ChatHistoryEntry> _chatHistory = new List<ChatHistoryEntry>();
        private readonly List<ScriptChoiceButton> _scriptChoiceButtons = new List<ScriptChoiceButton>();
        private readonly TwoBeolsikHangulComposer _hangulComposer = new TwoBeolsikHangulComposer();

        private RectTransform _root;
        private RectTransform _phoneFrame;
        private RectTransform _homeScreen;
        private RectTransform _chatScreen;
        private RectTransform _contactButton;
        private RectTransform _backButton;
        private RectTransform _sendButton;
        private RectTransform _inputButton;
        private RectTransform _inputTextRect;
        private RectTransform _messageArea;
        private RectTransform _messageContent;
        private RectTransform _scrollTrack;
        private RectTransform _scrollHandle;
        private RectTransform _typingIndicatorRow;
        private RectTransform _scriptChoicePanel;
        private RectTransform _resultOverlay;
        private Image _inputBackgroundImage;
        private CanvasGroup _inputReadyNoticeGroup;
        private Text _statusText;
        private CanvasGroup _homeGroup;
        private CanvasGroup _chatGroup;
        private Image _chatReferenceImage;
        private Text _inputText;
        private Text _inputPlaceholderText;
        private Image _unreadBadge;
        private Keyboard _subscribedKeyboard;
        private Coroutine _transitionRoutine;
        private Coroutine _chatRequestRoutine;
        private string _typedCommitted = string.Empty;
        private string _scenarioMemory = string.Empty;
        private string _lastPlayerMessage = string.Empty;
        private string _activeContactName = "가은";
        private bool _useLlmReplies;
        private bool _favoriteGameQuestionMode;
        private bool _messageCheckMode;
        private bool _chapter2ScriptMode;
        private bool _chapter2SelfieReportMode;
        private bool _chapter2FavoriteAnswerReady;
        private bool _chapter4ContactSelectMode;
        private bool _routeGaeunFirstTextMode;
        private bool _routeMinyongScriptMode;
        private bool _routeGaeunChatMode;
        private bool _autoCompleteWhenFinal;
        private bool _suppressFinalScoreMessage;
        private float _nextMessageTop;
        private float _contentHeight;
        private float _scrollOffset;
        private float _inputScrollOffset;
        private float _totalScore;
        private float _backspaceRepeatTimer;
        private float _manualHangulRepeatTimer;
        private bool _draggingMessages;
        private Vector2 _lastDragPosition;
        private string _queuedSubmitText = string.Empty;
        private int _caretIndex;
        private int _manualHangulRepeatIndex = -1;
        private int _scoredReplyCount;
        private bool _chatOpen;
        private bool _inputFocused;
        private bool _transitioning;
        private bool _replyTypingActive;
        private bool _awaitingApiReply;
        private bool _manualHangulInputEnabled = true;
        private bool _hasImeSelectedState;
        private bool _lastImeSelectedState;
        private bool _submitQueued;
        private bool _timeExpired;
        private bool _scoreSaved;
        private MiniGameSoundEffects _soundEffects;

        private static readonly ManualHangulKeyBinding[] ManualHangulKeys =
        {
            new ManualHangulKeyBinding(Key.Q, 'ㅂ', 'ㅃ'),
            new ManualHangulKeyBinding(Key.W, 'ㅈ', 'ㅉ'),
            new ManualHangulKeyBinding(Key.E, 'ㄷ', 'ㄸ'),
            new ManualHangulKeyBinding(Key.R, 'ㄱ', 'ㄲ'),
            new ManualHangulKeyBinding(Key.T, 'ㅅ', 'ㅆ'),
            new ManualHangulKeyBinding(Key.Y, 'ㅛ'),
            new ManualHangulKeyBinding(Key.U, 'ㅕ'),
            new ManualHangulKeyBinding(Key.I, 'ㅑ'),
            new ManualHangulKeyBinding(Key.O, 'ㅐ', 'ㅒ'),
            new ManualHangulKeyBinding(Key.P, 'ㅔ', 'ㅖ'),
            new ManualHangulKeyBinding(Key.A, 'ㅁ'),
            new ManualHangulKeyBinding(Key.S, 'ㄴ'),
            new ManualHangulKeyBinding(Key.D, 'ㅇ'),
            new ManualHangulKeyBinding(Key.F, 'ㄹ'),
            new ManualHangulKeyBinding(Key.G, 'ㅎ'),
            new ManualHangulKeyBinding(Key.H, 'ㅗ'),
            new ManualHangulKeyBinding(Key.J, 'ㅓ'),
            new ManualHangulKeyBinding(Key.K, 'ㅏ'),
            new ManualHangulKeyBinding(Key.L, 'ㅣ'),
            new ManualHangulKeyBinding(Key.Z, 'ㅋ'),
            new ManualHangulKeyBinding(Key.X, 'ㅌ'),
            new ManualHangulKeyBinding(Key.C, 'ㅊ'),
            new ManualHangulKeyBinding(Key.V, 'ㅍ'),
            new ManualHangulKeyBinding(Key.B, 'ㅠ'),
            new ManualHangulKeyBinding(Key.N, 'ㅜ'),
            new ManualHangulKeyBinding(Key.M, 'ㅡ')
        };

        public event Action<string> Completed;

        public void ConfigureScenarioMemory(string scenarioMemory)
        {
            _scenarioMemory = scenarioMemory ?? string.Empty;
        }

        public void ConfigureLlmReplies(bool useLlmReplies)
        {
            _useLlmReplies = useLlmReplies;
            _favoriteGameQuestionMode = false;
            _messageCheckMode = false;
            _chapter2ScriptMode = false;
            _chapter2SelfieReportMode = false;
            _chapter2FavoriteAnswerReady = false;
            _chapter4ContactSelectMode = false;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = false;
            _autoCompleteWhenFinal = false;
            _suppressFinalScoreMessage = false;
            _activeContactName = "가은";
        }

        public void ConfigureChatTurnLimit(int turnLimit)
        {
            chatTurnLimit = Mathf.Max(1, turnLimit);
        }

        public void ConfigureFavoriteGameQuestion()
        {
            _useLlmReplies = true;
            _favoriteGameQuestionMode = true;
            _messageCheckMode = false;
            _chapter2ScriptMode = false;
            _chapter2SelfieReportMode = false;
            _chapter2FavoriteAnswerReady = false;
            _chapter4ContactSelectMode = false;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = false;
            _autoCompleteWhenFinal = true;
            _suppressFinalScoreMessage = false;
            _activeContactName = "가은";
            chatTurnLimit = 1;
            conversationPrompt =
                "이 장면은 챕터2 늦은 새벽, 가은이 '현빈씨는 좋아하는 게임 있으세요?'라고 물어본 직후다. " +
                "플레이어의 답장이 자연스럽고 호감이 오를 만한지 평가한다. " +
                "정답 방향은 '저는 더파이널스 좋아해요.'처럼 더파이널스를 좋아한다고 답하는 것이다. " +
                "더파이널스, The Finals, 파이널스가 자연스럽게 포함되면 높은 점수를 준다. " +
                "무례하거나 엉뚱하거나 너무 부담스러운 답은 낮은 점수를 준다. " +
                "reply는 무시해도 되며 score만 정확히 준다.";
            _scenarioMemory =
                "가은은 자기소개 때 더 파이널스를 좋아한다고 말했고, 현빈은 그 말을 기억하고 있다. " +
                "가은은 늦은 새벽 아이템 기획 질문 뒤에 사적인 질문처럼 좋아하는 게임을 물어본다.";
        }

        public void ConfigureChapter2ScriptedPhone()
        {
            _useLlmReplies = true;
            _favoriteGameQuestionMode = false;
            _messageCheckMode = false;
            _chapter2ScriptMode = true;
            _chapter2SelfieReportMode = false;
            _chapter2FavoriteAnswerReady = false;
            _chapter4ContactSelectMode = false;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = false;
            _autoCompleteWhenFinal = true;
            _suppressFinalScoreMessage = false;
            _activeContactName = "가은";
            chatTurnLimit = 1;
            conversationPrompt =
                "이 장면은 챕터2 늦은 새벽, 가은이 먼저 '현빈씨 지금 뭐해요??'라고 톡을 보낸 뒤다. " +
                "대본상 현빈은 기획 질문에 답한 뒤, 마지막으로 가은의 '현빈씨는 좋아하는 게임 있으세요?' 질문에 답한다. " +
                "정답 방향은 더 파이널스를 좋아한다고 자연스럽게 말하는 것이다. " +
                "더파이널스, The Finals, 파이널스가 포함되면 높은 점수를 준다. " +
                "부담스럽거나 엉뚱하거나 대본 맥락을 무시한 답은 낮은 점수를 준다. " +
                "reply는 무시해도 되며 score만 정확히 준다.";
            _scenarioMemory =
                "가은은 자기소개 때 더 파이널스를 좋아한다고 말했고, 현빈은 그 말을 기억하고 있다. " +
                "방금 전까지 현빈은 드랍 아이템 기획을 설명했고, 가은은 고맙다고 답했다.";
        }

        public void ConfigureChapter2SelfieReportChat()
        {
            _useLlmReplies = false;
            _favoriteGameQuestionMode = false;
            _messageCheckMode = false;
            _chapter2ScriptMode = false;
            _chapter2SelfieReportMode = true;
            _chapter2FavoriteAnswerReady = false;
            _chapter4ContactSelectMode = false;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = false;
            _autoCompleteWhenFinal = true;
            _suppressFinalScoreMessage = false;
            _activeContactName = "\uAC00\uC740";
            chatTurnLimit = 1;
        }

        public void ConfigureRouteGaeunChat(string scenarioMemory)
        {
            _useLlmReplies = true;
            _favoriteGameQuestionMode = false;
            _messageCheckMode = false;
            _chapter2ScriptMode = false;
            _chapter2FavoriteAnswerReady = false;
            _chapter4ContactSelectMode = false;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = true;
            _autoCompleteWhenFinal = true;
            _suppressFinalScoreMessage = true;
            _activeContactName = "가은";
            chatTurnLimit = 5;
            _scenarioMemory = scenarioMemory ?? string.Empty;
            conversationPrompt =
                "이 장면은 챕터4 늦은 새벽, 가은이 먼저 연락해서 현빈과 가볍게 대화하는 장면이다. " +
                "현빈이 부담스럽지 않고 자연스럽게 대화하면 높은 점수를 준다. " +
                "너무 들이대거나, 엉뚱하거나, 상대 말을 무시하면 낮은 점수를 준다. " +
                "가은은 사람처럼 짧고 따뜻하게 답장하고, 이전 대화 내용을 기억해 다음 답장에 반영한다.";
        }

        public void ConfigureRouteChapter4GaeunFirstText(string scenarioMemory)
        {
            ConfigureLlmReplies(false);
            _routeGaeunFirstTextMode = true;
            _routeGaeunChatMode = false;
            _routeMinyongScriptMode = false;
            _activeContactName = "가은";
            chatTurnLimit = 1;
        }

        public void ConfigureRouteChapter4MinyongScript()
        {
            ConfigureLlmReplies(false);
            _routeMinyongScriptMode = true;
            _activeContactName = "민용";
            chatTurnLimit = 1;
        }

        public void ConfigureChapter4ContactSelect(string scenarioMemory)
        {
            ConfigureRouteGaeunChat(scenarioMemory);
            _chapter4ContactSelectMode = true;
            _routeGaeunFirstTextMode = false;
            _routeMinyongScriptMode = false;
            _routeGaeunChatMode = false;
        }

        public void ConfigureRouteChapter4ContactSelect(string scenarioMemory)
        {
            ConfigureChapter4ContactSelect(scenarioMemory);
        }

        public void ConfigureMessageCheck()
        {
            ConfigureChapter2ScriptedPhone();
        }

        public void Begin()
        {
            _root = GetComponent<RectTransform>();
            ClearChildren();
            BuildUi();
            _soundEffects = MiniGameSoundEffects.CreateMessenger(gameObject);
            if (_unreadBadge != null)
            {
                _soundEffects.PlayNotification();
            }

            SubscribeKeyboard();
            UpdateInputDisplay();
        }

        private void OnDisable()
        {
            ClearPendingReplyState();
            UnsubscribeKeyboard();
        }

        private void OnDestroy()
        {
            ClearPendingReplyState();
            UnsubscribeKeyboard();
        }

        private void Update()
        {
            if (WordSentenceClickBootstrap.IsMiniGamePaused)
            {
                return;
            }

            SubscribeKeyboard();
            AnimateHomeNotification();
            HandlePointerInput();

            if (_chatOpen)
            {
                UpdateChatProgress();
                HandleMessageScroll();
                ProcessKeyboardInput();
                UpdateInputDisplay();
                UpdatePendingReplies();
                UpdateInputInteractivity();
            }
        }

        private void BuildUi()
        {
            WordSentenceClickUi.Stretch(_root, 0f, 0f, 0f, 0f);

            var background = WordSentenceClickUi.AddPanel("Momo Talk Backdrop", _root, new Color(1f, 1f, 1f, 0f));
            background.raycastTarget = false;
            WordSentenceClickUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            _phoneFrame = WordSentenceClickUi.AddRect("Momo Talk Phone", _root);
            WordSentenceClickUi.Center(_phoneFrame, new Vector2(PhoneFrameWidth, PhoneFrameHeight), Vector2.zero);

            _homeScreen = WordSentenceClickUi.AddRect("Momo Talk Home Screen", _phoneFrame);
            WordSentenceClickUi.Stretch(_homeScreen, 0f, 0f, 0f, 0f);
            _homeGroup = _homeScreen.gameObject.AddComponent<CanvasGroup>();

            _chatScreen = WordSentenceClickUi.AddRect("Momo Talk Chat Screen", _phoneFrame);
            WordSentenceClickUi.Stretch(_chatScreen, 0f, 0f, 0f, 0f);
            _chatGroup = _chatScreen.gameObject.AddComponent<CanvasGroup>();

            _chatOpen = false;
            _inputFocused = false;
            _typedCommitted = string.Empty;
            _caretIndex = 0;
            _inputScrollOffset = 0f;
            _totalScore = 0f;
            _scoredReplyCount = 0;
            _timeExpired = false;
            _scoreSaved = false;
            _chatHistory.Clear();
            ClearPendingReplyState();

            BuildHomeScreen();
            BuildChatScreen();

            _chatScreen.gameObject.SetActive(false);
            _chatGroup.alpha = 0f;
        }

        private void BuildHomeScreen()
        {
            AddPhoneReferenceImage(_homeScreen, "Momo Talk Home Reference", HomePhoneSprite);

            _contactButton = WordSentenceClickUi.AddRoundedPanel("Incoming Talk Notification", _homeScreen, new Color(1f, 1f, 1f, 0.96f)).rectTransform;
            WordSentenceClickUi.StretchHorizontalFromTop(_contactButton, 22f, 22f, 168f, 82f);
            AddDefaultProfile("Home Notification Profile", _contactButton, 42f, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 0f));

            var name = WordSentenceClickUi.AddText("Home Notification Name", _contactButton, _activeContactName, 18, TextAnchor.MiddleLeft, TextDark, FontStyle.Bold);
            name.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(name.rectTransform, 78f, 72f, 10f, 40f);

            var preview = WordSentenceClickUi.AddText("Home Notification Preview", _contactButton, GetHomePreviewText(), 17, TextAnchor.MiddleLeft, TextSoft, FontStyle.Bold);
            preview.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(preview.rectTransform, 78f, 72f, 36f, 12f);

            var time = WordSentenceClickUi.AddText("Home Notification Time", _contactButton, "12:24", 13, TextAnchor.UpperRight, TalkPinkDark, FontStyle.Bold);
            time.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(time.rectTransform, 292f, 18f, 12f, 38f);

            _unreadBadge = WordSentenceClickUi.AddCircle("Unread Badge", _homeScreen, TalkPinkDark);
            SetAnchor(_unreadBadge.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(22f, 22f), new Vector2(84f, 84f));
            var unreadText = WordSentenceClickUi.AddText("Unread Text", _unreadBadge.transform, "1", 13, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            WordSentenceClickUi.Stretch(unreadText.rectTransform, 2f, 2f, 0f, 0f);
        }

        private string GetHomePreviewText()
        {
            if (_chapter2ScriptMode || _messageCheckMode)
            {
                return "현빈씨 지금 뭐해요??";
            }

            if (_chapter4ContactSelectMode)
            {
                return "늦은 새벽, 휴대폰을 확인한다";
            }

            if (_routeGaeunFirstTextMode)
            {
                return "가은에게 먼저 연락하기";
            }

            if (_routeMinyongScriptMode)
            {
                return "민용에게 먼저 연락하기";
            }

            if (_favoriteGameQuestionMode)
            {
                return "현빈씨는 좋아하는 게임 있으세요?";
            }

            if (_routeGaeunChatMode)
            {
                return "현빈씨 오늘도 수고 많으셨어요~";
            }

            return "현빈씨 오늘도 수고 많으셨어요~";
        }

        private void CreateHomeContactChoice(string name, string contactName, string preview, float top, Action onClick)
        {
            var card = WordSentenceClickUi.AddRoundedPanel(name, _homeScreen, new Color(1f, 1f, 1f, 0.96f)).rectTransform;
            WordSentenceClickUi.StretchHorizontalFromTop(card, 22f, 22f, top, 82f);
            AddDefaultProfile(name + " Profile", card, 42f, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 0f));

            var contact = WordSentenceClickUi.AddText(name + " Name", card, contactName, 18, TextAnchor.MiddleLeft, TextDark, FontStyle.Bold);
            contact.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(contact.rectTransform, 78f, 72f, 10f, 40f);

            var previewText = WordSentenceClickUi.AddText(name + " Preview", card, preview, 16, TextAnchor.MiddleLeft, TextSoft, FontStyle.Bold);
            previewText.resizeTextForBestFit = false;
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            WordSentenceClickUi.Stretch(previewText.rectTransform, 78f, 72f, 36f, 12f);

            _scriptChoiceButtons.Add(new ScriptChoiceButton { Rect = card, OnClick = onClick });
        }

        private void BuildChatScreen()
        {
            _chatReferenceImage = AddPhoneReferenceImage(_chatScreen, "Momo Talk Chat Reference", GetChatPhoneSpriteForActiveContact());

            _backButton = WordSentenceClickUi.AddRect("Back Button Hit Area", _chatScreen);
            SetAnchor(_backButton, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(70f, 74f), new Vector2(52f, -96f));

            _messageArea = WordSentenceClickUi.AddRect("Message Area", _chatScreen);
            WordSentenceClickUi.Stretch(_messageArea, 34f, 34f, MessageAreaTop, MessageAreaBottom);
            _messageArea.gameObject.AddComponent<RectMask2D>();

            var messageBackground = WordSentenceClickUi.AddPanel("Message Area Background", _messageArea, ChatBackground);
            messageBackground.raycastTarget = false;
            WordSentenceClickUi.Stretch(messageBackground.rectTransform, 0f, 0f, 0f, 0f);

            _messageContent = WordSentenceClickUi.AddRect("Message Content", _messageArea);
            WordSentenceClickUi.Stretch(_messageContent, 0f, 0f, 0f, 0f);
            _scrollTrack = WordSentenceClickUi.AddPillPanel("Chat Scroll Track", _messageArea, new Color(1f, 0.55f, 0.7f, 0.18f)).rectTransform;
            SetAnchor(_scrollTrack, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(5f, MessageViewportHeight - 28f), new Vector2(-6f, 0f));
            _scrollHandle = WordSentenceClickUi.AddPillPanel("Chat Scroll Handle", _messageArea, new Color(0.92f, 0.32f, 0.56f, 0.58f)).rectTransform;
            _nextMessageTop = MessageInitialTop;
            _contentHeight = MessageInitialTop;
            _scrollOffset = 0f;
            SetMessageScroll(0f);

            _statusText = WordSentenceClickUi.AddText(
                "Chat Score Status",
                _chatScreen,
                string.Empty,
                14,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            _statusText.font = ChatTextFont;
            _statusText.resizeTextForBestFit = false;
            _statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _statusText.verticalOverflow = VerticalWrapMode.Truncate;
            SetAnchor(_statusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(210f, 24f), new Vector2(0f, -108f));

            var inputBackground = WordSentenceClickUi.AddPillPanel("Message Input", _chatScreen, Color.white);
            _inputBackgroundImage = inputBackground;
            _inputButton = inputBackground.rectTransform;
            SetAnchor(_inputButton, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(282f, 54f), new Vector2(78f, 70f));
            _inputButton.gameObject.AddComponent<RectMask2D>();

            var inputReadyNotice = WordSentenceClickUi.AddPillPanel("Input Ready Notice", _chatScreen, new Color(0.96f, 0.36f, 0.6f, 0.94f));
            inputReadyNotice.raycastTarget = false;
            SetAnchor(inputReadyNotice.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(178f, 30f), new Vector2(0f, 124f));
            _inputReadyNoticeGroup = inputReadyNotice.gameObject.AddComponent<CanvasGroup>();
            _inputReadyNoticeGroup.alpha = 0f;
            inputReadyNotice.gameObject.SetActive(false);

            var inputReadyText = WordSentenceClickUi.AddText(
                "Input Ready Notice Text",
                inputReadyNotice.transform,
                "지금 답장하세요",
                14,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            inputReadyText.font = ChatTextFont;
            inputReadyText.raycastTarget = false;
            WordSentenceClickUi.Stretch(inputReadyText.rectTransform, 10f, 10f, 2f, 2f);

            _inputText = WordSentenceClickUi.AddText(
                "Input Text",
                _inputButton,
                string.Empty,
                18,
                TextAnchor.MiddleLeft,
                TextDark);
            _inputText.font = ChatTextFont;
            _inputText.supportRichText = false;
            _inputText.resizeTextForBestFit = false;
            _inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _inputText.verticalOverflow = VerticalWrapMode.Truncate;
            _inputText.raycastTarget = false;
            _inputTextRect = _inputText.rectTransform;
            SetAnchor(_inputTextRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1600f, 42f), new Vector2(18f, 4f));

            var placeholder = WordSentenceClickUi.AddText(
                "Input Placeholder",
                _inputButton,
                InputPlaceholder,
                18,
                TextAnchor.MiddleLeft,
                new Color(0.72f, 0.68f, 0.72f, 1f));
            placeholder.font = ChatTextFont;
            placeholder.supportRichText = false;
            placeholder.resizeTextForBestFit = false;
            placeholder.horizontalOverflow = HorizontalWrapMode.Overflow;
            placeholder.verticalOverflow = VerticalWrapMode.Truncate;
            placeholder.raycastTarget = false;
            SetAnchor(placeholder.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1600f, 42f), new Vector2(18f, 4f));
            _inputPlaceholderText = placeholder;

            _sendButton = WordSentenceClickUi.AddRect("Send Button Hit Area", _chatScreen);
            SetAnchor(_sendButton, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(66f, 66f), new Vector2(-48f, 70f));
            UpdateStatusText();
            AddOpeningMessages();

            return;
        }

#if false
            var header = WordSentenceClickUi.AddPanel("Chat Header", _chatScreen, TalkPink);
            WordSentenceClickUi.StretchHorizontalFromTop(header.rectTransform, 0f, 0f, 0f, ChatHeaderHeight);
            AddStatusBar(header.rectTransform);

            _backButton = AddHeaderIconImage(header.rectTransform, "Back Button", BackIconSprite, new Vector2(38f, -94f), new Vector2(42f, 42f));

            _chatNameText = WordSentenceClickUi.AddText("Chat Name", header.transform, _activeContactName, 30, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            _chatNameText.resizeTextForBestFit = false;
            _chatNameText.verticalOverflow = VerticalWrapMode.Overflow;
            SetAnchor(_chatNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(190f, 60f), new Vector2(82f, -80f));

            var online = WordSentenceClickUi.AddText("Online Text", header.transform, "온라인", 18, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.88f));
            online.resizeTextForBestFit = false;
            online.verticalOverflow = VerticalWrapMode.Overflow;
            SetAnchor(online.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(130f, 34f), new Vector2(82f, -114f));
            var onlineDot = WordSentenceClickUi.AddCircle("Online Dot", header.transform, new Color(0.26f, 0.82f, 0.38f, 1f));
            SetAnchor(onlineDot.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(14f, 14f), new Vector2(148f, -75f));

            AddHeaderSearchIcon(header.rectTransform, new Vector2(270f, -94f));
            AddHeaderCallIcon(header.rectTransform, new Vector2(340f, -94f));
            AddHeaderMenuIcon(header.rectTransform, new Vector2(408f, -94f));

            var chatBody = WordSentenceClickUi.AddPanel("Chat Body", _chatScreen, ChatBackground);
            WordSentenceClickUi.Stretch(chatBody.rectTransform, 0f, 0f, ChatHeaderHeight, ChatInputHeight);

            var security = WordSentenceClickUi.AddPillPanel("Security Notice", chatBody.transform, new Color(1f, 1f, 1f, 0.92f));
            WordSentenceClickUi.StretchHorizontalFromTop(security.rectTransform, 62f, 62f, 28f, 44f);
            var securityText = WordSentenceClickUi.AddText(
                "Security Notice Text",
                security.transform,
                "보안 연결이 설정된 1:1 모모톡입니다.",
                18,
                TextAnchor.MiddleCenter,
                new Color(0.42f, 0.4f, 0.44f, 1f));
            WordSentenceClickUi.Stretch(securityText.rectTransform, 14f, 14f, 4f, 4f);

            _messageArea = WordSentenceClickUi.AddRect("Message Area", chatBody.transform);
            WordSentenceClickUi.Stretch(_messageArea, 0f, 0f, MessageAreaTop, 0f);
            _messageArea.gameObject.AddComponent<RectMask2D>();

            _messageContent = WordSentenceClickUi.AddRect("Message Content", _messageArea);
            WordSentenceClickUi.Stretch(_messageContent, 0f, 0f, 0f, 0f);
            _scrollTrack = WordSentenceClickUi.AddPillPanel("Chat Scroll Track", _messageArea, new Color(1f, 0.55f, 0.7f, 0.22f)).rectTransform;
            SetAnchor(_scrollTrack, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(5f, MessageViewportHeight - 28f), new Vector2(-8f, 0f));
            _scrollHandle = WordSentenceClickUi.AddPillPanel("Chat Scroll Handle", _messageArea, new Color(0.92f, 0.32f, 0.56f, 0.64f)).rectTransform;
            _nextMessageTop = 18f;
            _contentHeight = 0f;
            _scrollOffset = 0f;
            AddOpeningMessages();

            var inputBar = WordSentenceClickUi.AddPanel("Chat Input Bar", _chatScreen, new Color(1f, 0.98f, 0.99f, 0.98f));
            WordSentenceClickUi.StretchHorizontalFromBottom(inputBar.rectTransform, 0f, 0f, 0f, ChatInputHeight);

            var plus = WordSentenceClickUi.AddText("Input Plus", inputBar.transform, "+", 38, TextAnchor.MiddleCenter, TalkPink, FontStyle.Bold);
            SetAnchor(plus.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(48f, 48f), new Vector2(38f, 0f));

            _inputButton = WordSentenceClickUi.AddPillPanel("Message Input", inputBar.transform, Color.white).rectTransform;
            SetAnchor(_inputButton, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(320f, 52f), new Vector2(78f, 0f));
            var inputOutline = _inputButton.gameObject.AddComponent<Outline>();
            inputOutline.effectColor = new Color(0.96f, 0.72f, 0.82f, 0.6f);
            inputOutline.effectDistance = new Vector2(1f, -1f);
            _inputButton.gameObject.AddComponent<RectMask2D>();

            _inputText = WordSentenceClickUi.AddText(
                "Input Text",
                _inputButton,
                string.Empty,
                20,
                TextAnchor.MiddleLeft,
                TextDark);
            _inputText.supportRichText = false;
            _inputText.resizeTextForBestFit = false;
            _inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _inputText.verticalOverflow = VerticalWrapMode.Truncate;
            _inputTextRect = _inputText.rectTransform;
            SetAnchor(_inputTextRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1600f, 44f), new Vector2(18f, 0f));

            var smile = WordSentenceClickUi.AddText("Smile Button", inputBar.transform, "☺", 32, TextAnchor.MiddleCenter, TalkPink, FontStyle.Bold);
            SetAnchor(smile.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 42f), new Vector2(-78f, 0f));

            _sendButton = WordSentenceClickUi.AddText("Send Button", inputBar.transform, "➤", 34, TextAnchor.MiddleCenter, TalkPink, FontStyle.Bold).rectTransform;
            SetAnchor(_sendButton, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(54f, 54f), new Vector2(-30f, 0f));
        }

#endif

        private static Image AddPhoneReferenceImage(RectTransform parent, string name, Sprite sprite)
        {
            var image = WordSentenceClickUi.AddPanel(name, parent, Color.white);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            WordSentenceClickUi.Stretch(image.rectTransform, 0f, 0f, 0f, 0f);
            return image;
        }

        private static Sprite HomePhoneSprite
        {
            get
            {
                if (!IsSpriteUsable(_homePhoneSprite))
                {
                    _homePhoneSprite = LoadPhoneReferenceSprite("WordSentenceClickPrototype/MomoTalkHomePhone");
                }

                return _homePhoneSprite;
            }
        }

        private static Sprite ChatPhoneSprite
        {
            get
            {
                if (!IsSpriteUsable(_chatPhoneSprite))
                {
                    _chatPhoneSprite = LoadPhoneReferenceSprite("WordSentenceClickPrototype/MomoTalkChatPhone");
                }

                return _chatPhoneSprite;
            }
        }

        private static Sprite ChatPhoneMinyongSprite
        {
            get
            {
                if (!IsSpriteUsable(_chatPhoneMinyongSprite))
                {
                    _chatPhoneMinyongSprite = LoadPhoneReferenceSprite("WordSentenceClickPrototype/MomoTalkChatPhoneMinyong");
                }

                return _chatPhoneMinyongSprite;
            }
        }

        private Sprite GetChatPhoneSpriteForActiveContact()
        {
            return string.Equals(_activeContactName, "민용", StringComparison.Ordinal)
                ? ChatPhoneMinyongSprite
                : ChatPhoneSprite;
        }

        private static Sprite Chapter2SituationReportPhotoSprite
        {
            get
            {
                if (!IsSpriteUsable(_chapter2SituationReportPhotoSprite))
                {
                    _chapter2SituationReportPhotoSprite = LoadPhoneReferenceSprite(Chapter2SituationReportPhotoResourcePath);
                }

                return _chapter2SituationReportPhotoSprite;
            }
        }

        private static Font ChatTextFont
        {
            get
            {
                if (_chatTextFont != null)
                {
                    return _chatTextFont;
                }

                _chatTextFont = Font.CreateDynamicFontFromOSFont(
                    new[]
                    {
                        "Malgun Gothic",
                        "맑은 고딕",
                        "Segoe UI",
                        "Arial"
                    },
                    32);

                return _chatTextFont != null ? _chatTextFont : WordSentenceClickUi.Font;
            }
        }

        private static Sprite LoadPhoneReferenceSprite(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                return sprite;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                texture = Texture2D.whiteTexture;
            }

            var createdSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            createdSprite.hideFlags = HideFlags.HideAndDontSave;
            return createdSprite;
        }

        private void AddOpeningMessages()
        {
            if (_routeGaeunFirstTextMode)
            {
                StartRouteChapter4GaeunFirstText();
                return;
            }

            if (_routeMinyongScriptMode)
            {
                StartRouteChapter4MinyongText();
                return;
            }

            if (_chapter4ContactSelectMode)
            {
                AddSystemNotice("늦은 새벽, 누구에게 연락할까?");
                ShowChapter4ContactChoices();
                return;
            }

            if (_chapter2ScriptMode)
            {
                AddScriptMessage(false, "현빈씨 지금 뭐해요??");
                ShowChapter2FirstChoices();
                return;
            }

            if (_chapter2SelfieReportMode)
            {
                StartCoroutine(Chapter2SelfiePath());
                return;
            }

            if (_favoriteGameQuestionMode)
            {
                AddScriptMessage(false, "혹시 하나만 더 물어봐도 돼요?");
                AddScriptMessage(true, "물론이죠.");
                AddScriptMessage(false, "현빈씨는 좋아하는 게임 있으세요?");
                return;
            }

            if (_routeGaeunChatMode)
            {
                ShowRouteGaeunOpeningChoices();
                return;
            }

            AddScriptMessage(false, "현빈씨 지금 뭐해요??");
        }

        private void AddScriptMessage(bool mine, string message)
        {
            AddMessage(mine, message);
            AddHistory(mine ? "player" : GetActiveContactRole(), message);
        }

        private string GetActiveContactRole()
        {
            return string.Equals(_activeContactName, "민용", StringComparison.Ordinal) ? "minyong" : "gaeun";
        }

        private void SetActiveContact(string contactName)
        {
            _activeContactName = string.IsNullOrWhiteSpace(contactName) ? "가은" : contactName.Trim();
            UpdateChatReferenceImage();
        }

        private void UpdateChatReferenceImage()
        {
            if (_chatReferenceImage != null)
            {
                _chatReferenceImage.sprite = GetChatPhoneSpriteForActiveContact();
            }
        }

        private void ShowChapter2FirstChoices()
        {
            ShowScriptChoices(
                new ScriptChoice("답장한다", () => StartCoroutine(Chapter2ReplyPath())),
                new ScriptChoice("무시한다", () => StartCoroutine(Chapter2IgnorePath())),
                new ScriptChoice("상황보고", () => StartCoroutine(Chapter2SelfieVideoPath())));
        }

        private void ShowChapter4ContactChoices()
        {
            ShowScriptChoices(
                new ScriptChoice("가은에게 선톡", StartChapter4GaeunFirstText),
                new ScriptChoice("민용에게 선톡", StartChapter4MinyongFirstText),
                new ScriptChoice("그냥 잔다", StartChapter4SleepGaeunChat));
        }

        private IEnumerator Chapter2ReplyPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "저 이제 잘 준비하고 있어요. 가은씨는 아직 안 주무세요?");
            yield return AddContactMessageAfterDelay("저 물어볼 게 있는데 질문해도 괜찮을까요?");
            ShowScriptChoices(new ScriptChoice("네, 괜찮아요. 편하게 물어보세요.", () => StartCoroutine(Chapter2PermissionPath())));
        }

        private IEnumerator Chapter2PermissionPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "네, 괜찮아요. 편하게 물어보세요.");
            yield return AddContactMessageAfterDelay("현빈씨가 아까 기획하셨던 아이템 부분이 혹시 드랍 아이템인가요?");
            ShowScriptChoices(new ScriptChoice("드랍 아이템이라고 설명한다", () => StartCoroutine(Chapter2DropItemPath())));
        }

        private IEnumerator Chapter2DropItemPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "네, 맞아요. 적을 처치했을 때 일정 확률로 떨어지고, 다음 웨이브 준비에 사용할 수 있도록 생각했어요.");
            yield return AddContactMessageAfterDelay("앗, 알려주셔서 고마워요!!");
            ShowScriptChoices(new ScriptChoice("더 물어봐도 된다고 말한다", () => StartCoroutine(Chapter2MoreQuestionPath())));
        }

        private IEnumerator Chapter2MoreQuestionPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "혹시 이해 안 되는 부분 있으면 언제든 물어보세요. 저 아직 안 자니까요.");
            yield return AddContactMessageAfterDelay("혹시 하나만 더 물어봐도 돼요?", 1.1f);
            ShowScriptChoices(new ScriptChoice("물론이죠.", () => StartCoroutine(Chapter2FavoriteQuestionPath())));
        }

        private IEnumerator Chapter2FavoriteQuestionPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "물론이죠.");
            yield return AddContactMessageAfterDelay("현빈씨는 좋아하는 게임 있으세요?");
            _chapter2FavoriteAnswerReady = true;
            _favoriteGameQuestionMode = true;
            FocusMessageInput();
        }

        private IEnumerator Chapter2IgnorePath()
        {
            ClearScriptChoices();
            _timeExpired = true;
            _scoreSaved = true;
            UpdateStatusText();
            yield return new WaitForSeconds(0.2f);
            _soundEffects?.PlayMessageFailed();
            ShowManualCompleteChoice("chapter2_ignore_failure");
        }

        private IEnumerator Chapter2SelfieVideoPath()
        {
            ClearScriptChoices();
            _timeExpired = true;
            _scoreSaved = true;
            UpdateStatusText();
            yield return new WaitForSeconds(0.15f);
            Completed?.Invoke("chapter2_selfie_video");
        }

        private IEnumerator Chapter2SelfiePath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "저 이제 자려고요 ㅎㅎ");
            AddPhotoMessage(true, Chapter2SituationReportPhotoSprite);
            AddSystemNotice("가은은 메시지를 읽고 답장하지 않는다.");
            _timeExpired = true;
            _scoreSaved = true;
            UpdateStatusText();
            yield return new WaitForSeconds(0.6f);
            _soundEffects?.PlayMessageFailed();
            ShowManualCompleteChoice("chapter2_selfie_failure");
        }

        private IEnumerator AddContactMessageAfterDelay(string message, float delay = 1f)
        {
            _replyTypingActive = true;
            ShowTypingIndicator();
            yield return new WaitForSeconds(delay);
            RemoveTypingIndicator();
            _replyTypingActive = false;
            AddScriptMessage(false, message);
            UpdateStatusText();
        }

        private void ShowScriptChoices(params ScriptChoice[] choices)
        {
            ClearScriptChoices();
            if (choices == null || choices.Length == 0)
            {
                return;
            }

            _inputFocused = false;
            CommitHangulComposition();
            _typedCommitted = string.Empty;
            _caretIndex = 0;
            _inputScrollOffset = 0f;
            UpdateInputDisplay();

            var panelHeight = Mathf.Clamp(14f + choices.Length * 46f, 58f, 170f);
            _scriptChoicePanel = WordSentenceClickUi.AddRect("Script Choice Row", _messageContent);
            WordSentenceClickUi.StretchHorizontalFromTop(_scriptChoicePanel, 0f, 0f, _nextMessageTop, panelHeight);

            var startY = (panelHeight * 0.5f) - 26f;
            for (var i = 0; i < choices.Length; i++)
            {
                var choice = choices[i];
                var buttonImage = WordSentenceClickUi.AddPillPanel("Script Choice " + i, _scriptChoicePanel, new Color(1f, 0.82f, 0.89f, 1f));
                var button = buttonImage.rectTransform;
                WordSentenceClickUi.Center(button, new Vector2(302f, 38f), new Vector2(0f, startY - i * 46f));

                var label = WordSentenceClickUi.AddText(
                    "Script Choice Text " + i,
                    button,
                    choice.Label,
                    14,
                    TextAnchor.MiddleCenter,
                    TextDark,
                    FontStyle.Bold);
                label.font = ChatTextFont;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 14;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                WordSentenceClickUi.Stretch(label.rectTransform, 12f, 12f, 4f, 4f);

                _scriptChoiceButtons.Add(new ScriptChoiceButton { Rect = button, OnClick = choice.OnClick });
            }

            _contentHeight = Mathf.Max(_contentHeight, _nextMessageTop + panelHeight + 14f);
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private void ClearScriptChoices()
        {
            var panel = _scriptChoicePanel;
            if (_scriptChoicePanel != null)
            {
                Destroy(_scriptChoicePanel.gameObject);
                _scriptChoicePanel = null;
            }

            for (var i = 0; i < _scriptChoiceButtons.Count; i++)
            {
                var rect = _scriptChoiceButtons[i].Rect;
                if (rect != null &&
                    rect.parent != null &&
                    (panel == null || !rect.IsChildOf(panel)))
                {
                    Destroy(rect.gameObject);
                }
            }

            _scriptChoiceButtons.Clear();
            _contentHeight = Mathf.Max(MessageInitialTop, _nextMessageTop + 14f);
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private void StartChapter4GaeunFirstText()
        {
            ClearScriptChoices();
            SetActiveContact("가은");
            _chapter4ContactSelectMode = false;
            StartCoroutine(Chapter4GaeunMoonlightFailurePath());
        }

        private void StartRouteChapter4GaeunFirstText()
        {
            ClearScriptChoices();
            SetActiveContact("가은");
            StartCoroutine(Chapter4GaeunMoonlightFailurePath());
        }

        private IEnumerator Chapter4GaeunMoonlightFailurePath()
        {
            AddScriptMessage(true, "밤의 달빛을 보니 가은씨가 떠오르네요….");
            AddScriptMessage(true, "^^;");
            yield return new WaitForSeconds(1f);
            AddSystemNotice("답장이 오지 않는다.");
            _soundEffects?.PlayMessageFailed();
            ShowManualCompleteChoice("chat_failure");
        }

        private void StartChapter4MinyongFirstText()
        {
            ClearScriptChoices();
            SetActiveContact("민용");
            _chapter4ContactSelectMode = false;
            ShowChapter4MinyongFirstMessageChoices();
        }

        private void ShowChapter4MinyongFirstMessageChoices()
        {
            ShowScriptChoices(
                new ScriptChoice("민용씨, 혹시 깨어 계세요?", () => StartCoroutine(Chapter4MinyongFirstMessagePath(
                    "민용씨, 혹시 깨어 계세요?",
                    "어, 깨어 있어요. 무슨 일이세요?",
                    true,
                    false))),
                new ScriptChoice("민용씨 뭐 하세요?", () => StartCoroutine(Chapter4MinyongFirstMessagePath(
                    "민용씨 뭐 하세요?",
                    "저 샤워하고 나서 머리 말리고 있어요~",
                    false,
                    false))),
                new ScriptChoice("오늘 커피 감사했어요.", () => StartCoroutine(Chapter4MinyongFirstMessagePath(
                    "오늘 커피 감사했어요.",
                    "별거 아니에요~ 현빈씨도 오늘 고생 많았어요.",
                    false,
                    true))));
        }

        private IEnumerator Chapter4MinyongFirstMessagePath(
            string playerMessage,
            string contactMessage,
            bool useShampooRequestPath,
            bool useCoffeeShampooRequestPath)
        {
            ClearScriptChoices();
            AddScriptMessage(true, playerMessage);
            yield return AddContactMessageAfterDelay(contactMessage, 1f);
            ShowScriptChoices(new ScriptChoice(
                useShampooRequestPath || useCoffeeShampooRequestPath
                    ? "샴푸를 빌릴 수 있는지 묻는다"
                    : "씻으러 간다고 답한다",
                () => StartCoroutine(useShampooRequestPath
                    ? Chapter4MinyongShampooRequestPath()
                    : useCoffeeShampooRequestPath
                        ? Chapter4MinyongCoffeeShampooRequestPath()
                        : Chapter4MinyongWashChoicePath())));
        }

        private IEnumerator Chapter4MinyongShampooRequestPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "씻으려는데 샴푸가 없어서 빌릴 수 있을까 해서요.");
            yield return AddContactMessageAfterDelay("아 그래요?? 제 샴푸 빌려드릴까요? 향 좋아요 ㅎㅎ", 1f);
            ShowScriptChoices(new ScriptChoice("오늘 커피에 감사한다", () => StartCoroutine(Chapter4MinyongCoffeeThanksPath())));
        }

        private IEnumerator Chapter4MinyongWashChoicePath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "저는 이제 씻으려고요. 오늘 커피도 사주시고 고마웠어요.");
            yield return AddContactMessageAfterDelay("아 그래요?? 제 샴푸 빌려드릴까요? 향 좋아요 ㅎㅎ", 1f);
            ShowScriptChoices(new ScriptChoice("샴푸를 부탁한다", () => StartCoroutine(Chapter4MinyongShampooChoicePath())));
        }

        private IEnumerator Chapter4MinyongCoffeeShampooRequestPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "혹시 민용씨, 제가 샴푸를 안 가져왔는데 샴푸 좀 빌릴 수 있을까요?");
            yield return AddContactMessageAfterDelay("아 그래요?? 제 샴푸 빌려드릴게요~ 향 좋아요 ㅎㅎ", 1f);
            ShowScriptChoices(new ScriptChoice("감사 인사를 전한다", () => StartCoroutine(Chapter4MinyongCoffeeShampooThanksPath())));
        }

        private IEnumerator Chapter4MinyongShampooChoicePath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "어, 마침 안 가져왔는데 잘됐네요. 고마워요.");
            yield return AddContactMessageAfterDelay("제가 가져다드릴게요.", 1f);
            ShowManualCompleteChoice("chat_minyong_success");
        }

        private IEnumerator Chapter4MinyongCoffeeThanksPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "감사합니다. 그리고 오늘 커피도 감사했어요.");
            yield return AddContactMessageAfterDelay("뭘요ㅎㅎ 샴푸 제가 가져다드릴게요.", 1f);
            ShowManualCompleteChoice("chat_minyong_success");
        }

        private IEnumerator Chapter4MinyongCoffeeShampooThanksPath()
        {
            ClearScriptChoices();
            AddScriptMessage(true, "감사합니다. 민용씨");
            yield return AddContactMessageAfterDelay("뭘요ㅎㅎ 샴푸 제가 가져다드릴게요.", 1f);
            ShowManualCompleteChoice("chat_minyong_success");
        }

        private void StartRouteChapter4MinyongText()
        {
            StartChapter4MinyongFirstText();
        }

        private void StartChapter4SleepGaeunChat()
        {
            ClearScriptChoices();
            SetActiveContact("가은");
            _chapter4ContactSelectMode = false;
            _routeGaeunChatMode = true;
            _useLlmReplies = true;
            _favoriteGameQuestionMode = false;
            _messageCheckMode = false;
            _autoCompleteWhenFinal = true;
            _suppressFinalScoreMessage = true;
            chatTurnLimit = 5;
            ShowRouteGaeunOpeningChoices();
        }

        private void ShowRouteGaeunOpeningChoices()
        {
            AddScriptMessage(false, "현빈씨 오늘도 수고 많으셨어요~");
            AddScriptMessage(true, "가은씨도 오늘 수고 많으셨어요!");
            FocusMessageInput();
        }

        private IEnumerator CompleteScriptPathAfterDelay(string resultKey, float delay)
        {
            _timeExpired = true;
            _scoreSaved = true;
            UpdateStatusText();
            yield return new WaitForSeconds(delay);
            if (!string.IsNullOrEmpty(resultKey) && resultKey.IndexOf("failure", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _soundEffects?.PlayMessageFailed();
            }

            Completed?.Invoke(resultKey);
        }

        private void AddMessage(bool mine, string message, bool playSound = true)
        {
            if (playSound && _soundEffects != null)
            {
                if (mine)
                {
                    _soundEffects.PlayMessageSend();
                }
                else
                {
                    _soundEffects.PlayMessageReceive();
                }
            }

            var lineCount = EstimateMessageLineCount(message);
            var bubbleWidth = CalculateBubbleWidth(message);
            var bubbleHeight = Mathf.Max(58f, 38f + (lineCount * 32f));
            var rowHeight = mine
                ? bubbleHeight + 28f
                : Mathf.Max(92f, bubbleHeight + 66f);
            var row = WordSentenceClickUi.AddRect(mine ? "Player Message Row" : "Ga Eun Message Row", _messageContent);
            WordSentenceClickUi.StretchHorizontalFromTop(row, 0f, 0f, _nextMessageTop, rowHeight);

            if (mine)
            {
                var bubbleColor = new Color(0.98f, 0.47f, 0.65f, 1f);
                var bubble = WordSentenceClickUi.AddSpeechBubble("Player Bubble", row, bubbleColor, true);
                SetAnchor(bubble.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(bubbleWidth, bubbleHeight), new Vector2(OutgoingBubbleRightX, -10f));

                var text = WordSentenceClickUi.AddText("Player Message Text", bubble.transform, message, 21, GetBubbleTextAnchor(), Color.white, FontStyle.Bold);
                ConfigureBubbleText(text, lineCount);
                WordSentenceClickUi.Stretch(text.rectTransform, 24f, 24f, 11f, 11f);

            }
            else
            {
                AddDefaultProfile("Ga Eun Profile", row, 48f, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, -48f));

                var speaker = WordSentenceClickUi.AddText("Contact Name", row, _activeContactName, 17, TextAnchor.MiddleLeft, TextSoft, FontStyle.Bold);
                SetAnchor(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, 24f), new Vector2(82f, -8f));

                var bubble = WordSentenceClickUi.AddSpeechBubble("Ga Eun Bubble", row, Color.white, false);
                SetAnchor(bubble.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(bubbleWidth, bubbleHeight), new Vector2(IncomingBubbleX, -38f));

                var text = WordSentenceClickUi.AddText("Ga Eun Message Text", bubble.transform, message, 21, GetBubbleTextAnchor(), TextDark, FontStyle.Bold);
                ConfigureBubbleText(text, lineCount);
                WordSentenceClickUi.Stretch(text.rectTransform, 24f, 24f, 11f, 11f);

            }

            _nextMessageTop += rowHeight + 10f;
            _contentHeight = _nextMessageTop + 14f;
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private void AddPhotoMessage(bool mine, Sprite sprite)
        {
            if (!IsSpriteUsable(sprite))
            {
                AddScriptMessage(mine, "[사진]");
                return;
            }

            var textureWidth = Mathf.Max(1f, sprite.rect.width);
            var textureHeight = Mathf.Max(1f, sprite.rect.height);
            var aspect = textureWidth / textureHeight;
            var photoWidth = 286f;
            var photoHeight = photoWidth / Mathf.Max(0.01f, aspect);
            if (photoHeight > 286f)
            {
                photoHeight = 286f;
                photoWidth = photoHeight * aspect;
            }

            photoWidth = Mathf.Clamp(photoWidth, 150f, 286f);
            photoHeight = Mathf.Clamp(photoHeight, 150f, 286f);

            var rowHeight = mine ? photoHeight + 32f : photoHeight + 70f;
            var row = WordSentenceClickUi.AddRect(mine ? "Player Photo Row" : "Ga Eun Photo Row", _messageContent);
            WordSentenceClickUi.StretchHorizontalFromTop(row, 0f, 0f, _nextMessageTop, rowHeight);

            if (!mine)
            {
                AddDefaultProfile("Ga Eun Photo Profile", row, 48f, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, -48f));
                var speaker = WordSentenceClickUi.AddText("Photo Contact Name", row, _activeContactName, 17, TextAnchor.MiddleLeft, TextSoft, FontStyle.Bold);
                SetAnchor(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, 24f), new Vector2(82f, -8f));
            }

            var maskImage = WordSentenceClickUi.AddRoundedPanel(mine ? "Player Photo Image Mask" : "Ga Eun Photo Image Mask", row, Color.white);
            SetAnchor(
                maskImage.rectTransform,
                mine ? new Vector2(1f, 1f) : new Vector2(0f, 1f),
                mine ? new Vector2(1f, 1f) : new Vector2(0f, 1f),
                new Vector2(photoWidth, photoHeight),
                mine ? new Vector2(OutgoingBubbleRightX, -14f) : new Vector2(IncomingBubbleX, -38f));
            var mask = maskImage.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var photo = WordSentenceClickUi.AddPanel("Photo Image", maskImage.rectTransform, Color.white);
            photo.sprite = sprite;
            photo.type = Image.Type.Simple;
            photo.preserveAspect = true;
            photo.raycastTarget = false;
            WordSentenceClickUi.Stretch(photo.rectTransform, 0f, 0f, 0f, 0f);

            AddHistory(mine ? "player" : GetActiveContactRole(), "[사진]");
            _nextMessageTop += rowHeight + 10f;
            _contentHeight = _nextMessageTop + 14f;
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private void AddSystemNotice(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var rowHeight = 38f;
            var row = WordSentenceClickUi.AddRect("Chat System Notice Row", _messageContent);
            WordSentenceClickUi.StretchHorizontalFromTop(row, 0f, 0f, _nextMessageTop, rowHeight);

            var text = WordSentenceClickUi.AddText("Chat System Notice", row, message, 13, TextAnchor.MiddleCenter, TextSoft, FontStyle.Bold);
            text.font = ChatTextFont;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 13;
            WordSentenceClickUi.Stretch(text.rectTransform, 32f, 32f, 0f, 0f);

            _nextMessageTop += rowHeight + 8f;
            _contentHeight = _nextMessageTop + 14f;
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private static void ConfigureBubbleText(Text text, int lineCount)
        {
            text.font = ChatTextFont;
            text.supportRichText = false;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = lineCount <= 1 ? 1f : 1.14f;
            text.alignment = GetBubbleTextAnchor();
        }

        private static TextAnchor GetBubbleTextAnchor()
        {
            return TextAnchor.MiddleCenter;
        }

        private static float CalculateBubbleWidth(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return 96f;
            }

            var maxContentWidth = MessageBubbleMaxWidth - 42f;
            var maxLineWidth = 0f;
            var lineWidth = 0f;
            var visibleLength = 0;
            for (var i = 0; i < message.Length; i++)
            {
                var character = message[i];
                if (character == '\n')
                {
                    maxLineWidth = Mathf.Max(maxLineWidth, lineWidth);
                    lineWidth = 0f;
                    continue;
                }

                visibleLength++;
                var characterWidth = character <= 0x007f ? 12f : 20f;
                if (lineWidth > 0f && lineWidth + characterWidth > maxContentWidth)
                {
                    maxLineWidth = Mathf.Max(maxLineWidth, lineWidth);
                    lineWidth = characterWidth;
                }
                else
                {
                    lineWidth += characterWidth;
                }
            }

            maxLineWidth = Mathf.Max(maxLineWidth, lineWidth);
            var preferredWidth = maxLineWidth + 56f;
            if (visibleLength >= 12)
            {
                preferredWidth = Mathf.Max(preferredWidth, MessageBubbleMaxWidth * 0.82f);
            }

            if (visibleLength >= 22)
            {
                preferredWidth = MessageBubbleMaxWidth;
            }

            return Mathf.Clamp(preferredWidth, 118f, MessageBubbleMaxWidth);
        }

        private static int EstimateMessageLineCount(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return 1;
            }

            var lineCount = 1;
            var lineWidth = 0f;
            for (var i = 0; i < message.Length; i++)
            {
                var character = message[i];
                if (character == '\n')
                {
                    lineCount++;
                    lineWidth = 0f;
                    continue;
                }

                lineWidth += character <= 0x007f ? 12f : 20f;
                if (lineWidth > MessageBubbleMaxWidth - 56f)
                {
                    lineCount++;
                    lineWidth = character <= 0x007f ? 12f : 20f;
                }
            }

            return Mathf.Clamp(lineCount, 1, 24);
        }

        private void HandleMessageScroll()
        {
            if (_messageArea == null || Mouse.current == null)
            {
                return;
            }

            var pointerPosition = Mouse.current.position.ReadValue();
            var pointerInMessages = RectTransformUtility.RectangleContainsScreenPoint(_messageArea, pointerPosition, null);
            if (pointerInMessages)
            {
                var wheel = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f)
                {
                    var wheelSteps = Mathf.Abs(wheel) >= 10f ? wheel / 120f : wheel;
                    SetMessageScroll(_scrollOffset - wheelSteps * MouseWheelScrollPixels);
                }

                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    _draggingMessages = true;
                    _lastDragPosition = pointerPosition;
                }
            }

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                _draggingMessages = false;
            }

            if (!_draggingMessages || !Mouse.current.leftButton.isPressed)
            {
                return;
            }

            var delta = pointerPosition - _lastDragPosition;
            _lastDragPosition = pointerPosition;
            SetMessageScroll(_scrollOffset + delta.y);
        }

        private void UpdateChatProgress()
        {
            if (_scoreSaved || _timeExpired)
            {
                UpdateStatusText();
                return;
            }

            if (_scoredReplyCount < GetChatTurnLimit())
            {
                UpdateStatusText();
                return;
            }

            _timeExpired = true;
            _inputFocused = false;
            CommitHangulComposition();
            _typedCommitted = string.Empty;
            _caretIndex = 0;
            _inputScrollOffset = 0f;
            _pendingCharacters.Clear();
            ResetManualHangulRepeat();
            UpdateInputDisplay();
            UpdateStatusText();

            if (!_awaitingApiReply)
            {
                SaveFinalScoreAndShowResult();
            }
        }

        private void SetMessageScroll(float value)
        {
            _scrollOffset = Mathf.Clamp(value, 0f, Mathf.Max(0f, _contentHeight - MessageViewportHeight));
            if (_messageContent != null)
            {
                _messageContent.anchoredPosition = new Vector2(0f, _scrollOffset);
            }

            UpdateScrollHandle();
        }

        private void UpdateScrollHandle()
        {
            if (_scrollTrack == null || _scrollHandle == null)
            {
                return;
            }

            var maxScroll = Mathf.Max(0f, _contentHeight - MessageViewportHeight);
            var hasScroll = maxScroll > 0.01f;
            _scrollTrack.gameObject.SetActive(hasScroll);
            _scrollHandle.gameObject.SetActive(hasScroll);
            if (!hasScroll)
            {
                return;
            }

            var handleHeight = Mathf.Clamp(MessageViewportHeight * (MessageViewportHeight / Mathf.Max(MessageViewportHeight, _contentHeight)), 54f, MessageViewportHeight - 32f);
            var trackHeight = MessageViewportHeight - 28f;
            var usableHeight = Mathf.Max(1f, trackHeight - handleHeight);
            var normalized = Mathf.Clamp01(_scrollOffset / maxScroll);
            var topY = (trackHeight - handleHeight) * 0.5f;
            SetAnchor(
                _scrollHandle,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(5f, handleHeight),
                new Vector2(-8f, topY - usableHeight * normalized));
        }

        private void HandlePointerInput()
        {
            if (_transitioning || !WordSentenceClickUi.TryGetPrimaryClick(out var screenPosition))
            {
                return;
            }

            if (!_chatOpen)
            {
                if (InvokeClickedScriptChoice(screenPosition))
                {
                    return;
                }

                if (IsClicked(_contactButton, screenPosition))
                {
                    StartTransition(OpenChatRoutine());
                }

                return;
            }

            if (InvokeClickedScriptChoice(screenPosition))
            {
                return;
            }

            if (_resultOverlay != null)
            {
                return;
            }

            if (IsClicked(_backButton, screenPosition))
            {
                StartTransition(OpenHomeRoutine());
                return;
            }

            if (IsReplyInputLocked())
            {
                return;
            }

            if (IsClicked(_inputButton, screenPosition))
            {
                _inputFocused = true;
                MoveCaretToPointer(screenPosition);
                UpdateInputDisplay();
                return;
            }

            if (IsClicked(_sendButton, screenPosition))
            {
                QueueSubmitCurrentMessage();
            }
        }

        private bool InvokeClickedScriptChoice(Vector2 screenPosition)
        {
            for (var i = _scriptChoiceButtons.Count - 1; i >= 0; i--)
            {
                var choice = _scriptChoiceButtons[i];
                if (choice == null ||
                    choice.Rect == null ||
                    !choice.Rect.gameObject.activeInHierarchy ||
                    !IsClicked(choice.Rect, screenPosition))
                {
                    continue;
                }

                var action = choice.OnClick;
                _soundEffects?.PlaySelect();
                action?.Invoke();
                return true;
            }

            return false;
        }

        private void ProcessKeyboardInput()
        {
            var keyboard = Keyboard.current;
            if (!_inputFocused || keyboard == null)
            {
                _pendingCharacters.Clear();
                return;
            }

            if (IsReplyInputLocked())
            {
                _pendingCharacters.Clear();
                ResetManualHangulRepeat();
                return;
            }

            if (_submitQueued)
            {
                ApplyPendingTextInput(_manualHangulInputEnabled);
                return;
            }

            UpdateHangulInputMode(keyboard);

            if (string.IsNullOrEmpty(_hangulComposer.CompositionText))
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame)
                {
                    _caretIndex = Mathf.Max(0, _caretIndex - 1);
                }

                if (keyboard.rightArrowKey.wasPressedThisFrame)
                {
                    _caretIndex = Mathf.Min(_typedCommitted.Length, _caretIndex + 1);
                }

                if (keyboard.homeKey.wasPressedThisFrame)
                {
                    _caretIndex = 0;
                }

                if (keyboard.endKey.wasPressedThisFrame)
                {
                    _caretIndex = _typedCommitted.Length;
                }
            }

            HandleBackspaceInput(keyboard);

            if (keyboard.deleteKey.wasPressedThisFrame &&
                string.IsNullOrEmpty(_hangulComposer.CompositionText) &&
                _caretIndex < _typedCommitted.Length)
            {
                _typedCommitted = _typedCommitted.Remove(_caretIndex, 1);
            }

            var usedManualHangul = false;
            if (_manualHangulInputEnabled)
            {
                usedManualHangul = ProcessManualHangulInput(keyboard);
            }
            else
            {
                ResetManualHangulRepeat();
            }

            var suppressTextInputCharacters = _manualHangulInputEnabled;
            ApplyPendingTextInput(suppressTextInputCharacters);

            if (WasSubmitPressed())
            {
                QueueSubmitCurrentMessage();
            }

            _pendingCharacters.Clear();
        }

        private void QueueSubmitCurrentMessage()
        {
            if (_submitQueued || IsReplyInputLocked())
            {
                return;
            }

            _queuedSubmitText = string.Empty;
            _submitQueued = true;

            StartCoroutine(SubmitCurrentMessageWhenInputSettles());
        }

        private IEnumerator SubmitCurrentMessageWhenInputSettles()
        {
            for (var i = 0; i < SubmitInputSettleFrames; i++)
            {
                yield return null;
            }

            ApplyPendingTextInput(_manualHangulInputEnabled);
            CommitHangulComposition();
            _queuedSubmitText = GetLiveInputText();

            var submitText = _queuedSubmitText;
            _queuedSubmitText = string.Empty;
            _submitQueued = false;
            SendCurrentMessage(submitText);
        }

        private void ApplyPendingTextInput(bool suppressTextInputCharacters)
        {
            if (_pendingCharacters.Count <= 0)
            {
                return;
            }

            for (var i = 0; i < _pendingCharacters.Count; i++)
            {
                var character = _pendingCharacters[i];
                if (suppressTextInputCharacters && ShouldSkipTextInputAfterManualHangul(character))
                {
                    continue;
                }

                if (!char.IsControl(character))
                {
                    CommitHangulComposition();
                    InsertTextAtCaret(character.ToString());
                }
            }

            if (!suppressTextInputCharacters)
            {
                _hangulComposer.Reset();
            }

            _pendingCharacters.Clear();
        }

        private void UpdateHangulInputMode(Keyboard keyboard)
        {
            var imeSelected = keyboard.imeSelected != null && keyboard.imeSelected.isPressed;
            var hasImeState = keyboard.imeSelected != null;
            if (hasImeState && !_hasImeSelectedState)
            {
                _hasImeSelectedState = true;
                _lastImeSelectedState = imeSelected;
                _manualHangulInputEnabled = imeSelected;
            }

            var imeStateChanged = hasImeState && _hasImeSelectedState && imeSelected != _lastImeSelectedState;
            var hangulTogglePressed = keyboard.rightAltKey.wasPressedThisFrame ||
                                      (keyboard.imeSelected != null && keyboard.imeSelected.wasPressedThisFrame);

            if (imeStateChanged)
            {
                SetManualHangulInputEnabled(imeSelected);
            }
            else if (hangulTogglePressed)
            {
                SetManualHangulInputEnabled(!_manualHangulInputEnabled);
            }

            if (hasImeState)
            {
                _lastImeSelectedState = imeSelected;
            }
        }

        private void SetManualHangulInputEnabled(bool enabled)
        {
            if (_manualHangulInputEnabled == enabled)
            {
                return;
            }

            CommitHangulComposition();
            _manualHangulInputEnabled = enabled;
            ResetManualHangulRepeat();
            _pendingCharacters.Clear();
        }

        private void CommitHangulComposition()
        {
            var composition = _hangulComposer.CompositionText;
            if (!string.IsNullOrEmpty(composition))
            {
                InsertTextAtCaret(composition);
            }

            _hangulComposer.Reset();
        }

        private bool ProcessManualHangulInput(Keyboard keyboard)
        {
            var shiftPressed = keyboard.shiftKey.isPressed;
            var usedManualHangul = false;
            for (var i = 0; i < ManualHangulKeys.Length; i++)
            {
                var binding = ManualHangulKeys[i];
                if (keyboard[binding.key].wasPressedThisFrame)
                {
                    InsertTextAtCaret(_hangulComposer.Type(binding.GetJamo(shiftPressed)));
                    _manualHangulRepeatIndex = i;
                    _manualHangulRepeatTimer = HangulInitialRepeatDelay;
                    usedManualHangul = true;
                }
            }

            if (_manualHangulRepeatIndex < 0 ||
                _manualHangulRepeatIndex >= ManualHangulKeys.Length ||
                !keyboard[ManualHangulKeys[_manualHangulRepeatIndex].key].isPressed)
            {
                if (!IsAnyManualHangulKeyPressed(keyboard))
                {
                    _manualHangulRepeatIndex = -1;
                    _manualHangulRepeatTimer = 0f;
                }

                return usedManualHangul;
            }

            if (usedManualHangul)
            {
                return true;
            }

            _manualHangulRepeatTimer -= Time.unscaledDeltaTime;
            if (_manualHangulRepeatTimer > 0f)
            {
                return false;
            }

            var repeatBinding = ManualHangulKeys[_manualHangulRepeatIndex];
            InsertTextAtCaret(_hangulComposer.Type(repeatBinding.GetJamo(shiftPressed)));
            _manualHangulRepeatTimer = HangulRepeatInterval;
            usedManualHangul = true;
            return usedManualHangul;
        }

        private void ResetManualHangulRepeat()
        {
            _manualHangulRepeatIndex = -1;
            _manualHangulRepeatTimer = 0f;
        }

        private static bool IsAnyManualHangulKeyPressed(Keyboard keyboard)
        {
            for (var i = 0; i < ManualHangulKeys.Length; i++)
            {
                if (keyboard[ManualHangulKeys[i].key].isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleBackspaceInput(Keyboard keyboard)
        {
            if (!keyboard.backspaceKey.isPressed)
            {
                _backspaceRepeatTimer = 0f;
                return;
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                DeleteBeforeCaret();
                _backspaceRepeatTimer = BackspaceInitialRepeatDelay;
                return;
            }

            _backspaceRepeatTimer -= Time.unscaledDeltaTime;
            if (_backspaceRepeatTimer > 0f)
            {
                return;
            }

            DeleteBeforeCaret();
            _backspaceRepeatTimer = BackspaceRepeatInterval;
        }

        private void DeleteBeforeCaret()
        {
            if (!_hangulComposer.Backspace() && _caretIndex > 0)
            {
                _typedCommitted = _typedCommitted.Remove(_caretIndex - 1, 1);
                _caretIndex--;
            }
        }

        private static bool ShouldSkipTextInputAfterManualHangul(char character)
        {
            return char.IsLetter(character) ||
                   (character >= '\u3131' && character <= '\u3163') ||
                   (character >= '\uac00' && character <= '\ud7a3');
        }

        private void InsertTextAtCaret(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            _caretIndex = Mathf.Clamp(_caretIndex, 0, _typedCommitted.Length);
            _typedCommitted = _typedCommitted.Insert(_caretIndex, value);
            _caretIndex += value.Length;
            _soundEffects?.PlayTyping();
        }

        private void MoveCaretToPointer(Vector2 screenPosition)
        {
            if (_inputButton == null)
            {
                return;
            }

            var composition = _hangulComposer.CompositionText;
            if (!string.IsNullOrEmpty(composition))
            {
                InsertTextAtCaret(composition);
                _hangulComposer.Reset();
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_inputButton, screenPosition, null, out var localPoint))
            {
                return;
            }

            var x = localPoint.x - _inputButton.rect.xMin - 18f + _inputScrollOffset;
            _caretIndex = GetCaretIndexAtInputX(_typedCommitted, x);
        }

        private void SendCurrentMessage(string submitText = null)
        {
            if (_timeExpired || _scoreSaved)
            {
                return;
            }

            var liveText = (submitText ?? GetLiveInputText()).Trim();
            if (string.IsNullOrEmpty(liveText))
            {
                if (!_timeExpired && !_scoreSaved)
                {
                    FocusMessageInput();
                }

                return;
            }

            AddMessage(true, liveText);
            AddHistory("player", liveText);
            _lastPlayerMessage = liveText;
            if (_chapter2FavoriteAnswerReady)
            {
                _favoriteGameQuestionMode = true;
            }

            _typedCommitted = string.Empty;
            _caretIndex = 0;
            _inputScrollOffset = 0f;
            _hangulComposer.Reset();
            _awaitingApiReply = true;
            _replyTypingActive = true;
            _inputFocused = false;
            ShowTypingIndicator();
            UpdateStatusText();
            _chatRequestRoutine = StartCoroutine(_useLlmReplies
                ? RequestGaeunReply(liveText)
                : ReplyWithDotAfterDelay());

            UpdateInputDisplay();
        }

        private void UpdatePendingReplies()
        {
            if (_replyTypingActive)
            {
                AnimateTypingIndicator();
            }
        }

        private bool IsReplyInputLocked()
        {
            return _awaitingApiReply ||
                   _timeExpired ||
                   _scoreSaved ||
                   _replyTypingActive ||
                   _typingIndicatorRow != null ||
                   _scriptChoiceButtons.Count > 0;
        }

        private IEnumerator RequestGaeunReply(string playerMessage)
        {
            var endpointUrl = ResolveChatEndpointUrl();
            if (string.IsNullOrWhiteSpace(endpointUrl))
            {
                HandleGaeunReplyError("Momo Talk endpoint URL is not configured.");
                yield break;
            }

            var request = new MomoTalkChatRequest
            {
                playerName = string.IsNullOrWhiteSpace(playerName) ? "\uD604\uBE48" : playerName.Trim(),
                message = playerMessage,
                totalScore = _totalScore,
                conversationPrompt = conversationPrompt ?? string.Empty,
                scenarioMemory = _scenarioMemory,
                history = BuildFullHistory()
            };
            var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(request));

            using (var unityRequest = new UnityWebRequest(endpointUrl, UnityWebRequest.kHttpVerbPOST))
            {
                unityRequest.uploadHandler = new UploadHandlerRaw(body);
                unityRequest.downloadHandler = new DownloadHandlerBuffer();
                unityRequest.timeout = Mathf.Max(1, chatApiTimeoutSeconds);
                unityRequest.SetRequestHeader("Content-Type", "application/json");

                yield return unityRequest.SendWebRequest();

                if (unityRequest.result != UnityWebRequest.Result.Success)
                {
                    HandleGaeunReplyError(BuildRequestError(unityRequest));
                    yield break;
                }

                MomoTalkChatResponse response;
                try
                {
                    response = JsonUtility.FromJson<MomoTalkChatResponse>(unityRequest.downloadHandler.text);
                }
                catch (Exception exception)
                {
                    HandleGaeunReplyError("Failed to parse Momo Talk response: " + exception.Message + "\n" + unityRequest.downloadHandler.text);
                    yield break;
                }

                HandleGaeunReply(response);
            }
        }

        private IEnumerator ReplyWithDotAfterDelay()
        {
            yield return new WaitForSeconds(SimpleReplyDelaySeconds);
            HandleGaeunReply(new MomoTalkChatResponse
            {
                score = 0f,
                reply = "알겠어요."
            });
        }

        private string ResolveChatEndpointUrl()
        {
#if UNITY_EDITOR
            if (useProductionEndpointInEditor && !string.IsNullOrWhiteSpace(productionChatEndpointUrl))
            {
                return productionChatEndpointUrl;
            }

            return editorChatEndpointUrl;
#else
            return productionChatEndpointUrl;
#endif
        }

        private static string BuildRequestError(UnityWebRequest request)
        {
            var body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (string.IsNullOrWhiteSpace(body))
            {
                return request.responseCode > 0
                    ? request.responseCode + ": " + request.error
                    : request.error;
            }

            return request.responseCode + ": " + request.error + "\n" + body;
        }

        private ChatHistoryEntry[] BuildFullHistory()
        {
            var result = new ChatHistoryEntry[_chatHistory.Count];
            for (var i = 0; i < _chatHistory.Count; i++)
            {
                var entry = _chatHistory[i];
                result[i] = new ChatHistoryEntry
                {
                    role = entry.role,
                    text = entry.text
                };
            }

            return result;
        }

        private void AddHistory(string role, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _chatHistory.Add(new ChatHistoryEntry
            {
                role = role,
                text = text.Trim()
            });
        }

        private void HandleGaeunReply(MomoTalkChatResponse response)
        {
            _chatRequestRoutine = null;
            RemoveTypingIndicator();
            _awaitingApiReply = false;
            _replyTypingActive = false;

            var score = Mathf.Clamp(response != null ? response.score : 0f, 0f, 10f);
            var reply = response != null && response.reply != null ? response.reply.Trim() : string.Empty;
            if (string.IsNullOrEmpty(reply))
            {
                reply = BuildFallbackReply(score);
            }

            if (_favoriteGameQuestionMode)
            {
                HandleFavoriteGameQuestionReply(score);
                return;
            }

            _totalScore += score;
            _scoredReplyCount++;
            SaveCurrentScore();

            AddMessage(false, reply);
            AddHistory("gaeun", reply);
            UpdateStatusText();

            if (_messageCheckMode)
            {
                _timeExpired = true;
                _scoreSaved = true;
                StartCoroutine(CompleteFavoriteGameAfterDelay("message_checked"));
                return;
            }

            if (_timeExpired || _scoredReplyCount >= GetChatTurnLimit())
            {
                _timeExpired = true;
                SaveFinalScoreAndShowResult();
                return;
            }

            FocusMessageInput();
        }

        private void HandleGaeunReplyError(string error)
        {
            _chatRequestRoutine = null;
            Debug.LogError("Momo Talk API failed: " + error, this);
            RemoveTypingIndicator();
            _awaitingApiReply = false;
            _replyTypingActive = false;
            _soundEffects?.PlayMessageFailed();
            if (_favoriteGameQuestionMode)
            {
                HandleFavoriteGameQuestionReply(ScoreFavoriteGameReply(_lastPlayerMessage));
                return;
            }

            AddMessage(false, "\uC557, \uC7A0\uAE50 \uC5F0\uACB0\uC774 \uBD88\uC548\uC815\uD55C \uAC83 \uAC19\uC544\uC694. \uB2E4\uC2DC \uB9D0\uD574\uC904\uB798\uC694?", false);
            UpdateStatusText();

            if (_timeExpired)
            {
                SaveFinalScoreAndShowResult();
                return;
            }

            FocusMessageInput();
        }

        private void HandleFavoriteGameQuestionReply(float apiScore)
        {
            var score = Mathf.Max(Mathf.Clamp(apiScore, 0f, 10f), ScoreFavoriteGameReply(_lastPlayerMessage));
            var success = score >= FavoriteGamePassScore;
            _totalScore += score;
            _scoredReplyCount++;
            SaveCurrentScore();

            if (success)
            {
                AddScriptMessage(false, "오!!! 저도 그거 좋아해요!");
                AddScriptMessage(true, "아까 자기소개하실 때 말씀하셔서 반가웠어요. 저도 가끔 하는데 잘하지는 못해요.");
                AddScriptMessage(false, "다음에 같이 한번 해요!");
                AddScriptMessage(true, "좋아요. 게임잼 끝나고 꼭 같이 해요.");
            }
            else
            {
                AddScriptMessage(false, "아~ ㅎㅎ ;;");
                AddScriptMessage(true, "가은씨, 저랑 방금 말한 게임 하실래요?");
            }

            _timeExpired = true;
            _scoreSaved = true;
            UpdateStatusText();
            if (_autoCompleteWhenFinal)
            {
                var resultKey = success ? "favorite_game_success" : "favorite_game_failure";
                if (_chapter2ScriptMode || _messageCheckMode)
                {
                    ShowManualCompleteChoice(resultKey);
                }
                else
                {
                    StartCoroutine(CompleteFavoriteGameAfterDelay(resultKey));
                }
            }
        }

        private void ShowManualCompleteChoice(string resultKey)
        {
            ShowScriptChoices(new ScriptChoice("다음 챕터로", () =>
            {
                ClearScriptChoices();
                Completed?.Invoke(resultKey);
            }));
        }

        private void ShowChatResultWindow(string resultKey, bool success)
        {
            ClearScriptChoices();
            ClearResultWindow();

            _inputFocused = false;
            CommitHangulComposition();
            _typedCommitted = string.Empty;
            _caretIndex = 0;
            _inputScrollOffset = 0f;
            UpdateInputDisplay();

            var dimmer = WordSentenceClickUi.AddPanel("Chat Result Overlay", _chatScreen, new Color(0.2f, 0.08f, 0.14f, 0.38f));
            dimmer.raycastTarget = true;
            _resultOverlay = dimmer.rectTransform;
            WordSentenceClickUi.Stretch(_resultOverlay, 0f, 0f, 0f, 0f);

            var card = WordSentenceClickUi.AddRoundedPanel("Chat Result Card", _resultOverlay, Color.white);
            SetAnchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(372f, 292f), new Vector2(0f, 12f));
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = success ? TalkPinkDark : new Color(0.82f, 0.58f, 0.66f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var title = WordSentenceClickUi.AddText(
                "Chat Result Title",
                card.transform,
                success ? "야외 공원 해금" : "대화 결과",
                28,
                TextAnchor.MiddleCenter,
                success ? TalkPinkDark : TextDark,
                FontStyle.Bold);
            title.font = ChatTextFont;
            title.resizeTextForBestFit = false;
            SetAnchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(320f, 52f), new Vector2(0f, -48f));

            var requiredScore = RouteChatPassAverageScore * GetChatTurnLimit();
            var score = WordSentenceClickUi.AddText(
                "Chat Result Score",
                card.transform,
                string.Format("총점 {0:0.#} / 필요 {1:0.#}", _totalScore, requiredScore),
                22,
                TextAnchor.MiddleCenter,
                TextDark,
                FontStyle.Bold);
            score.font = ChatTextFont;
            score.resizeTextForBestFit = false;
            SetAnchor(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(320f, 44f), new Vector2(0f, -100f));

            var message = WordSentenceClickUi.AddText(
                "Chat Result Message",
                card.transform,
                success
                    ? "대화 조건을 채웠어.\n야외 공원 장면으로 이동할 수 있어."
                    : "점수가 조금 부족해.\n다음 장면으로 진행할게.",
                19,
                TextAnchor.MiddleCenter,
                TextSoft,
                FontStyle.Bold);
            message.font = ChatTextFont;
            message.resizeTextForBestFit = false;
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetAnchor(message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(322f, 84f), new Vector2(0f, -158f));

            var buttonImage = WordSentenceClickUi.AddPillPanel("Chat Result Confirm Button", card.transform, TalkPink);
            var button = buttonImage.rectTransform;
            SetAnchor(button, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(244f, 48f), new Vector2(0f, 44f));
            var buttonText = WordSentenceClickUi.AddText(
                "Chat Result Confirm Text",
                button,
                "다음 챕터로",
                18,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            buttonText.font = ChatTextFont;
            buttonText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(buttonText.rectTransform, 12f, 12f, 4f, 4f);

            _scriptChoiceButtons.Add(new ScriptChoiceButton
            {
                Rect = button,
                OnClick = () => CompleteFromResultWindow(resultKey)
            });
        }

        private void CompleteFromResultWindow(string resultKey)
        {
            ClearResultWindow();
            Completed?.Invoke(resultKey);
        }

        private void ClearResultWindow()
        {
            if (_resultOverlay == null)
            {
                return;
            }

            var overlay = _resultOverlay;
            _resultOverlay = null;
            ClearScriptChoices();
            if (overlay != null)
            {
                Destroy(overlay.gameObject);
            }
        }

        private static float ScoreFavoriteGameReply(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return 0f;
            }

            var normalized = message.Trim().ToLowerInvariant()
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace("_", string.Empty);

            if (normalized.Contains("더파이널스") ||
                normalized.Contains("더파이널") ||
                normalized.Contains("thefinals") ||
                normalized.Contains("finals"))
            {
                return 9.5f;
            }

            if (normalized.Contains("좋아") || normalized.Contains("게임"))
            {
                return 4f;
            }

            return 1.5f;
        }

        private IEnumerator CompleteFavoriteGameAfterDelay(string resultKey)
        {
            yield return new WaitForSeconds(2.4f);
            if (!string.IsNullOrEmpty(resultKey) && resultKey.IndexOf("failure", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _soundEffects?.PlayMessageFailed();
            }

            Completed?.Invoke(resultKey);
        }

        private static string BuildFallbackReply(float score)
        {
            if (score >= 7.5f)
            {
                return "\uC624, \uC88B\uC740\uB370\uC694? \uADF8 \uBC29\uD5A5 \uC7AC\uBC0C\uC744 \uAC83 \uAC19\uC544\uC694!! \uC870\uAE08\uB9CC \uB354 \uB4E4\uB824\uC8FC\uC138\uC694.";
            }

            if (score >= 4.5f)
            {
                return "\uC544~ \uBB34\uC2A8 \uB290\uB08C\uC778\uC9C0\uB294 \uC54C \uAC83 \uAC19\uC544\uC694. \uC870\uAE08\uB9CC \uB354 \uC598\uAE30\uD574\uBCFC\uAE4C\uC694?";
            }

            return "\uC557... \uADF8\uAC74 \uC870\uAE08 \uBD80\uB2F4\uC2A4\uB7EC\uC6CC\uC694. \uB2E4\uB978 \uC774\uC57C\uAE30 \uD574\uBCFC\uAE4C\uC694?";
        }

        private void SaveCurrentScore()
        {
            PlayerPrefs.SetFloat(TotalScorePrefsKey, _totalScore);
            PlayerPrefs.SetInt(ReplyCountPrefsKey, _scoredReplyCount);
            PlayerPrefs.Save();
        }

        private void SaveFinalScoreAndShowResult()
        {
            if (_scoreSaved)
            {
                return;
            }

            _scoreSaved = true;
            _awaitingApiReply = false;
            _replyTypingActive = false;
            RemoveTypingIndicator();
            SaveCurrentScore();
            PlayerPrefs.SetString(LastSavedAtPrefsKey, DateTime.UtcNow.ToString("O"));
            PlayerPrefs.Save();

            if (_autoCompleteWhenFinal && !_favoriteGameQuestionMode)
            {
                var averageScore = _scoredReplyCount > 0 ? _totalScore / _scoredReplyCount : 0f;
                var resultKey = averageScore >= RouteChatPassAverageScore ? "chat_success" : "chat_failure";
                ShowChatResultWindow(resultKey, averageScore >= RouteChatPassAverageScore);
                UpdateStatusText();
                return;
            }

            if (!_suppressFinalScoreMessage)
            {
                AddMessage(false, string.Format("\uB300\uD654 {0}\uD68C \uC644\uB8CC! \uC9C0\uAE08\uAE4C\uC9C0 \uB300\uD654 \uC810\uC218\uB294 {1:0.0}\uC810\uC774\uC5D0\uC694.", GetChatTurnLimit(), _totalScore));
            }

            UpdateStatusText();
        }

        private void UpdateStatusText()
        {
            if (_statusText == null)
            {
                return;
            }

            _statusText.text = string.Empty;
        }

        private int GetChatTurnLimit()
        {
            return Mathf.Max(1, chatTurnLimit);
        }

        private void UpdateInputInteractivity()
        {
            var canType = CanAcceptKeyboardInput();
            UpdateInputReadyCue(canType);
            if (canType && _inputFocused)
            {
                UpdateInputDisplay();
            }
        }

        private bool CanAcceptKeyboardInput()
        {
            return _chatOpen &&
                   !_transitioning &&
                   _resultOverlay == null &&
                   !_submitQueued &&
                   !IsReplyInputLocked();
        }

        private void UpdateInputReadyCue(bool visible)
        {
            if (_inputReadyNoticeGroup != null)
            {
                var noticeObject = _inputReadyNoticeGroup.gameObject;
                if (visible)
                {
                    if (!noticeObject.activeSelf)
                    {
                        noticeObject.SetActive(true);
                    }

                    var pulse = 0.78f + Mathf.Sin(Time.unscaledTime * 6.8f) * 0.16f;
                    _inputReadyNoticeGroup.alpha = Mathf.Clamp01(pulse);
                    _inputReadyNoticeGroup.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6.8f) * 0.018f);
                }
                else
                {
                    _inputReadyNoticeGroup.alpha = 0f;
                    _inputReadyNoticeGroup.transform.localScale = Vector3.one;
                    if (noticeObject.activeSelf)
                    {
                        noticeObject.SetActive(false);
                    }
                }
            }

            if (_inputBackgroundImage != null)
            {
                if (visible)
                {
                    var pulse = 0.5f + Mathf.Sin(Time.unscaledTime * 6.8f) * 0.5f;
                    _inputBackgroundImage.color = Color.Lerp(Color.white, new Color(1f, 0.88f, 0.93f, 1f), pulse * 0.45f);
                }
                else
                {
                    _inputBackgroundImage.color = Color.white;
                }
            }
        }

        private void FocusMessageInput()
        {
            _inputFocused = true;
            UpdateInputDisplay();
        }

        private void ShowTypingIndicator()
        {
            RemoveTypingIndicator();

            const float rowHeight = 74f;
            _typingIndicatorRow = WordSentenceClickUi.AddRect("Ga Eun Typing Row", _messageContent);
            WordSentenceClickUi.StretchHorizontalFromTop(_typingIndicatorRow, 0f, 0f, _nextMessageTop, rowHeight);
            AddDefaultProfile("Ga Eun Typing Profile", _typingIndicatorRow, 48f, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, -48f));

            var speaker = WordSentenceClickUi.AddText("Contact Typing Name", _typingIndicatorRow, _activeContactName, 17, TextAnchor.MiddleLeft, TextSoft, FontStyle.Bold);
            SetAnchor(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, 24f), new Vector2(82f, -8f));

            var bubble = WordSentenceClickUi.AddSpeechBubble("Ga Eun Typing Bubble", _typingIndicatorRow, Color.white, false);
            SetAnchor(bubble.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, 46f), new Vector2(IncomingBubbleX, -36f));

            _typingDots.Clear();
            for (var i = 0; i < 3; i++)
            {
                var dot = WordSentenceClickUi.AddCircle("Typing Dot " + i, bubble.transform, new Color(0.68f, 0.66f, 0.7f, 1f));
                WordSentenceClickUi.Center(dot.rectTransform, new Vector2(10f, 10f), new Vector2(-20f + i * 20f, 0f));
                _typingDots.Add(dot);
            }

            _contentHeight = Mathf.Max(_contentHeight, _nextMessageTop + rowHeight + 14f);
            SetMessageScroll(Mathf.Max(0f, _contentHeight - MessageViewportHeight));
        }

        private void AnimateTypingIndicator()
        {
            for (var i = 0; i < _typingDots.Count; i++)
            {
                var dot = _typingDots[i];
                if (dot == null)
                {
                    continue;
                }

                var pulse = 0.55f + Mathf.Sin((Time.unscaledTime * 7.5f) + i * 1.35f) * 0.25f;
                dot.color = new Color(0.68f, 0.66f, 0.7f, Mathf.Clamp01(pulse + 0.2f));
                dot.rectTransform.localScale = Vector3.one * (0.92f + Mathf.Clamp01(pulse) * 0.28f);
            }
        }

        private void RemoveTypingIndicator()
        {
            _typingDots.Clear();
            if (_typingIndicatorRow == null)
            {
                return;
            }

            Destroy(_typingIndicatorRow.gameObject);
            _typingIndicatorRow = null;
        }

        private void ClearPendingReplyState()
        {
            if (_chatRequestRoutine != null)
            {
                StopCoroutine(_chatRequestRoutine);
                _chatRequestRoutine = null;
            }

            _awaitingApiReply = false;
            _replyTypingActive = false;
            _submitQueued = false;
            _queuedSubmitText = string.Empty;
            _pendingCharacters.Clear();
            ResetManualHangulRepeat();
            RemoveTypingIndicator();
            ClearScriptChoices();
            ClearResultWindow();
        }

        private void UpdateInputDisplay()
        {
            if (_inputText == null)
            {
                return;
            }

            var liveText = GetLiveInputText();
            if (_inputPlaceholderText != null)
            {
                _inputPlaceholderText.gameObject.SetActive(string.IsNullOrEmpty(liveText));
            }

            if (string.IsNullOrEmpty(liveText))
            {
                _inputText.text = string.Empty;
                _inputText.color = new Color(0.72f, 0.68f, 0.72f, 1f);
                _inputScrollOffset = 0f;
                if (_inputTextRect != null)
                {
                    _inputTextRect.anchoredPosition = new Vector2(18f, 4f);
                }

                return;
            }

            var composition = _hangulComposer.CompositionText;
            var liveCaretIndex = Mathf.Clamp(_caretIndex + composition.Length, 0, liveText.Length);
            var cursor = _inputFocused && Mathf.FloorToInt(Time.unscaledTime * 2.2f) % 2 == 0 ? "|" : string.Empty;
            _inputText.text = liveText.Insert(liveCaretIndex, cursor);
            _inputText.color = TextDark;
            UpdateInputScroll(liveCaretIndex);
        }

        private string GetLiveInputText()
        {
            var caret = Mathf.Clamp(_caretIndex, 0, _typedCommitted.Length);
            return _typedCommitted.Insert(caret, _hangulComposer.CompositionText);
        }

        private void UpdateInputScroll(int liveCaretIndex)
        {
            if (_inputTextRect == null)
            {
                return;
            }

            var liveText = GetLiveInputText();
            var caretX = MeasureInputTextWidth(liveText.Substring(0, Mathf.Clamp(liveCaretIndex, 0, liveText.Length)));
            var textWidth = MeasureInputTextWidth(liveText);
            var maxScroll = Mathf.Max(0f, textWidth - InputViewportWidth + 22f);
            if (caretX - _inputScrollOffset > InputViewportWidth - 24f)
            {
                _inputScrollOffset = caretX - InputViewportWidth + 24f;
            }
            else if (caretX - _inputScrollOffset < 0f)
            {
                _inputScrollOffset = caretX;
            }

            _inputScrollOffset = Mathf.Clamp(_inputScrollOffset, 0f, maxScroll);
            _inputTextRect.anchoredPosition = new Vector2(18f - _inputScrollOffset, 4f);
        }

        private int GetCaretIndexAtInputX(string text, float localX)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            for (var i = 0; i < text.Length; i++)
            {
                var left = MeasureInputTextWidth(text.Substring(0, i));
                var right = MeasureInputTextWidth(text.Substring(0, i + 1));
                if (localX < (left + right) * 0.5f)
                {
                    return i;
                }
            }

            return text.Length;
        }

        private float MeasureInputTextWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            if (_inputText == null)
            {
                return text.Length * 12f;
            }

            var height = _inputTextRect != null ? Mathf.Max(42f, _inputTextRect.rect.height) : 42f;
            var settings = _inputText.GetGenerationSettings(new Vector2(10000f, height));
            return _inputText.cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / _inputText.pixelsPerUnit;
        }

        private void StartTransition(IEnumerator routine)
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
            }

            _transitionRoutine = StartCoroutine(routine);
        }

        private IEnumerator OpenChatRoutine()
        {
            _transitioning = true;
            _chatScreen.gameObject.SetActive(true);
            _chatScreen.anchoredPosition = new Vector2(70f, 0f);
            _chatGroup.alpha = 0f;

            for (var time = 0f; time < 0.28f; time += Time.deltaTime)
            {
                var t = Smooth01(time / 0.28f);
                _homeGroup.alpha = 1f - t;
                _homeScreen.anchoredPosition = new Vector2(-70f * t, 0f);
                _chatGroup.alpha = t;
                _chatScreen.anchoredPosition = new Vector2(70f * (1f - t), 0f);
                yield return null;
            }

            _homeScreen.gameObject.SetActive(false);
            _homeScreen.anchoredPosition = Vector2.zero;
            _homeGroup.alpha = 1f;
            _chatScreen.anchoredPosition = Vector2.zero;
            _chatGroup.alpha = 1f;
            _chatOpen = true;
            _soundEffects?.PlayChatOpen();
            var canFocusInput = _scriptChoiceButtons.Count == 0 && !IsReplyInputLocked();
            _inputFocused = canFocusInput;
            _transitioning = false;
            UpdateInputInteractivity();
            if (canFocusInput)
            {
                FocusMessageInput();
            }

            if (_unreadBadge != null)
            {
                _unreadBadge.gameObject.SetActive(false);
            }
        }

        private IEnumerator OpenHomeRoutine()
        {
            _transitioning = true;
            ClearPendingReplyState();
            _homeScreen.gameObject.SetActive(true);
            _homeScreen.anchoredPosition = new Vector2(-70f, 0f);
            _homeGroup.alpha = 0f;

            for (var time = 0f; time < 0.24f; time += Time.deltaTime)
            {
                var t = Smooth01(time / 0.24f);
                _chatGroup.alpha = 1f - t;
                _chatScreen.anchoredPosition = new Vector2(70f * t, 0f);
                _homeGroup.alpha = t;
                _homeScreen.anchoredPosition = new Vector2(-70f * (1f - t), 0f);
                yield return null;
            }

            _chatScreen.gameObject.SetActive(false);
            _chatScreen.anchoredPosition = Vector2.zero;
            _chatGroup.alpha = 1f;
            _homeScreen.anchoredPosition = Vector2.zero;
            _homeGroup.alpha = 1f;
            _chatOpen = false;
            _inputFocused = false;
            _transitioning = false;
        }

        private void AnimateHomeNotification()
        {
            if (_chatOpen || _transitioning || _contactButton == null)
            {
                return;
            }

            var pulse = 1f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.012f;
            _contactButton.localScale = new Vector3(pulse, pulse, 1f);

            if (_unreadBadge != null && _unreadBadge.gameObject.activeSelf)
            {
                var badgePulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.08f;
                _unreadBadge.rectTransform.localScale = new Vector3(badgePulse, badgePulse, 1f);
            }
        }

        private void AddStatusBar(RectTransform parent)
        {
            var time = WordSentenceClickUi.AddText("Status Time", parent, "12:30", 18, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            time.resizeTextForBestFit = false;
            WordSentenceClickUi.StretchHorizontalFromTop(time.rectTransform, 24f, 250f, 12f, 24f);

            var status = WordSentenceClickUi.AddText("Status Icons", parent, "▴ ▰ 100%", 16, TextAnchor.MiddleRight, Color.white, FontStyle.Bold);
            status.resizeTextForBestFit = false;
            WordSentenceClickUi.StretchHorizontalFromTop(status.rectTransform, 250f, 24f, 12f, 24f);
        }

        private static void AddMomoCenterLogo(RectTransform parent)
        {
            var group = WordSentenceClickUi.AddRect("Momo Center Logo", parent);
            WordSentenceClickUi.Center(group, new Vector2(280f, 280f), new Vector2(0f, -8f));

            var outer = WordSentenceClickUi.AddCircle("Momo Logo Outer", group, Color.white);
            WordSentenceClickUi.Center(outer.rectTransform, new Vector2(160f, 160f), new Vector2(0f, 56f));

            var inner = WordSentenceClickUi.AddCircle("Momo Logo Inner", group, new Color(1f, 0.68f, 0.79f, 1f));
            WordSentenceClickUi.Center(inner.rectTransform, new Vector2(108f, 108f), new Vector2(0f, 42f));

            var point = WordSentenceClickUi.AddCircle("Momo Logo Point", group, Color.white);
            WordSentenceClickUi.Center(point.rectTransform, new Vector2(82f, 82f), new Vector2(0f, 126f));

            var tail = WordSentenceClickUi.AddPillPanel("Momo Logo Tail", group, Color.white);
            WordSentenceClickUi.Center(tail.rectTransform, new Vector2(52f, 30f), new Vector2(58f, -6f));
            tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);

            var eyeLeft = WordSentenceClickUi.AddPillPanel("Momo Logo Eye Left", group, Color.white);
            WordSentenceClickUi.Center(eyeLeft.rectTransform, new Vector2(18f, 42f), new Vector2(-24f, 43f));

            var eyeRight = WordSentenceClickUi.AddPillPanel("Momo Logo Eye Right", group, Color.white);
            WordSentenceClickUi.Center(eyeRight.rectTransform, new Vector2(18f, 42f), new Vector2(24f, 43f));

            var title = WordSentenceClickUi.AddText(
                "Momo Logo Text",
                group,
                "MOMO",
                50,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(260f, 64f), new Vector2(0f, -70f));

            var subTitle = WordSentenceClickUi.AddText(
                "Momo Logo Sub Text",
                group,
                "TALK",
                29,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            WordSentenceClickUi.Center(subTitle.rectTransform, new Vector2(190f, 42f), new Vector2(0f, -120f));
        }

        private static void AddHeaderFriendIcon(RectTransform parent, Vector2 offset)
        {
            AddHeaderIconImage(parent, "Header Friend Icon", FriendIconSprite, offset, new Vector2(44f, 44f));
        }

        private static void AddHeaderSearchIcon(RectTransform parent, Vector2 offset)
        {
            AddHeaderIconImage(parent, "Header Search Icon", SearchIconSprite, offset, new Vector2(45f, 45f));
        }

        private static void AddHeaderCallIcon(RectTransform parent, Vector2 offset)
        {
            AddHeaderIconImage(parent, "Header Call Icon", CallIconSprite, offset, new Vector2(45f, 45f));
        }

        private static void AddHeaderMenuIcon(RectTransform parent, Vector2 offset)
        {
            AddHeaderIconImage(parent, "Header Menu Icon", MenuIconSprite, offset, new Vector2(45f, 45f));
        }

        private static RectTransform AddHeaderIconImage(
            RectTransform parent,
            string name,
            Sprite sprite,
            Vector2 offset,
            Vector2 size)
        {
            var image = WordSentenceClickUi.AddPanel(name, parent, Color.white);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
            SetAnchor(image.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), size, offset);
            return image.rectTransform;
        }

        private static Sprite BackIconSprite
        {
            get
            {
                if (!IsSpriteUsable(_backIconSprite))
                {
                    _backIconSprite = CreateHeaderIconSprite(DrawBackIcon);
                }

                return _backIconSprite;
            }
        }

        private static Sprite FriendIconSprite
        {
            get
            {
                if (!IsSpriteUsable(_friendIconSprite))
                {
                    _friendIconSprite = CreateHeaderIconSprite(DrawFriendIcon);
                }

                return _friendIconSprite;
            }
        }

        private static Sprite SearchIconSprite
        {
            get
            {
                if (!IsSpriteUsable(_searchIconSprite))
                {
                    _searchIconSprite = CreateHeaderIconSprite(DrawSearchIcon);
                }

                return _searchIconSprite;
            }
        }

        private static Sprite CallIconSprite
        {
            get
            {
                if (!IsSpriteUsable(_callIconSprite))
                {
                    _callIconSprite = CreateHeaderIconSprite(DrawCallIcon);
                }

                return _callIconSprite;
            }
        }

        private static Sprite MenuIconSprite
        {
            get
            {
                if (!IsSpriteUsable(_menuIconSprite))
                {
                    _menuIconSprite = CreateHeaderIconSprite(DrawMenuIcon);
                }

                return _menuIconSprite;
            }
        }

        private static bool IsSpriteUsable(Sprite sprite)
        {
            return sprite != null && sprite.texture != null;
        }

        [Serializable]
        private sealed class MomoTalkChatRequest
        {
            public string playerName;
            public string message;
            public float totalScore;
            public string conversationPrompt;
            public string scenarioMemory;
            public ChatHistoryEntry[] history;
        }

        [Serializable]
        private sealed class MomoTalkChatResponse
        {
            public float score;
            public string reply;
        }

        [Serializable]
        private sealed class ChatHistoryEntry
        {
            public string role;
            public string text;
        }

        private sealed class ScriptChoice
        {
            public readonly string Label;
            public readonly Action OnClick;

            public ScriptChoice(string label, Action onClick)
            {
                Label = label;
                OnClick = onClick;
            }
        }

        private sealed class ScriptChoiceButton
        {
            public RectTransform Rect;
            public Action OnClick;
        }

        private delegate void HeaderIconPainter(Color[] pixels, int size);

        private static Sprite CreateHeaderIconSprite(HeaderIconPainter painter)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.clear;
            }

            painter(pixels, size);
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void DrawBackIcon(Color[] pixels, int size)
        {
            DrawLine(pixels, size, new Vector2(61f, 18f), new Vector2(31f, 48f), 8f);
            DrawLine(pixels, size, new Vector2(31f, 48f), new Vector2(61f, 78f), 8f);
        }

        private static void DrawFriendIcon(Color[] pixels, int size)
        {
            DrawCircleStroke(pixels, size, new Vector2(37f, 35f), 13f, 6f);
            DrawCircleStroke(pixels, size, new Vector2(37f, 72f), 27f, 7f, 180f, 360f);
            DrawLine(pixels, size, new Vector2(66f, 43f), new Vector2(66f, 70f), 7f);
            DrawLine(pixels, size, new Vector2(52f, 56f), new Vector2(80f, 56f), 7f);
        }

        private static void DrawSearchIcon(Color[] pixels, int size)
        {
            DrawCircleStroke(pixels, size, new Vector2(41f, 42f), 22f, 7f);
            DrawLine(pixels, size, new Vector2(58f, 59f), new Vector2(78f, 79f), 7f);
        }

        private static void DrawCallIcon(Color[] pixels, int size)
        {
            DrawLine(pixels, size, new Vector2(31f, 22f), new Vector2(43f, 35f), 9f);
            DrawLine(pixels, size, new Vector2(43f, 35f), new Vector2(38f, 45f), 9f);
            DrawLine(pixels, size, new Vector2(38f, 45f), new Vector2(51f, 59f), 9f);
            DrawLine(pixels, size, new Vector2(51f, 59f), new Vector2(61f, 54f), 9f);
            DrawLine(pixels, size, new Vector2(61f, 54f), new Vector2(74f, 67f), 9f);
            DrawLine(pixels, size, new Vector2(28f, 19f), new Vector2(36f, 11f), 8f);
            DrawLine(pixels, size, new Vector2(73f, 68f), new Vector2(81f, 60f), 8f);
        }

        private static void DrawMenuIcon(Color[] pixels, int size)
        {
            DrawLine(pixels, size, new Vector2(23f, 28f), new Vector2(73f, 28f), 8f);
            DrawLine(pixels, size, new Vector2(23f, 48f), new Vector2(73f, 48f), 8f);
            DrawLine(pixels, size, new Vector2(23f, 68f), new Vector2(73f, 68f), 8f);
        }

        private static void DrawLine(Color[] pixels, int size, Vector2 from, Vector2 to, float width)
        {
            var halfWidth = width * 0.5f;
            var minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - halfWidth - 2f));
            var maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + halfWidth + 2f));
            var minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - halfWidth - 2f));
            var maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + halfWidth + 2f));

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var distance = DistanceToSegment(new Vector2(x + 0.5f, y + 0.5f), from, to);
                    PaintAlpha(pixels, size, x, y, halfWidth + 1f - distance);
                }
            }
        }

        private static void DrawCircleStroke(
            Color[] pixels,
            int size,
            Vector2 center,
            float radius,
            float width,
            float startAngle = 0f,
            float endAngle = 360f)
        {
            var halfWidth = width * 0.5f;
            var minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - halfWidth - 2f));
            var maxX = Mathf.Min(size - 1, Mathf.CeilToInt(center.x + radius + halfWidth + 2f));
            var minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - halfWidth - 2f));
            var maxY = Mathf.Min(size - 1, Mathf.CeilToInt(center.y + radius + halfWidth + 2f));

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    var delta = point - center;
                    var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                    if (angle < 0f)
                    {
                        angle += 360f;
                    }

                    if (angle < startAngle || angle > endAngle)
                    {
                        continue;
                    }

                    var distance = Mathf.Abs(delta.magnitude - radius);
                    PaintAlpha(pixels, size, x, y, halfWidth + 1f - distance);
                }
            }
        }

        private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            var segment = to - from;
            var denominator = Vector2.Dot(segment, segment);
            if (denominator <= Mathf.Epsilon)
            {
                return Vector2.Distance(point, from);
            }

            var amount = Mathf.Clamp01(Vector2.Dot(point - from, segment) / denominator);
            return Vector2.Distance(point, from + (segment * amount));
        }

        private static void PaintAlpha(Color[] pixels, int size, int x, int y, float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= 0f)
            {
                return;
            }

            var index = y * size + x;
            if (alpha > pixels[index].a)
            {
                pixels[index] = new Color(1f, 1f, 1f, alpha);
            }
        }

        private static RectTransform AddNavItem(RectTransform parent, string iconValue, string label, float x, bool active)
        {
            var color = active ? TalkPinkDark : TalkPink;
            var item = WordSentenceClickUi.AddRect("Nav Item - " + label, parent);
            SetAnchor(item, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(82f, 78f), new Vector2(x, 0f));

            var icon = WordSentenceClickUi.AddText("Nav Icon", item, iconValue, 28, TextAnchor.MiddleCenter, color, FontStyle.Bold);
            SetAnchor(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(66f, 34f), new Vector2(0f, 14f));

            var text = WordSentenceClickUi.AddText("Nav Label", item, label, 15, TextAnchor.MiddleCenter, color, FontStyle.Bold);
            SetAnchor(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(82f, 24f), new Vector2(0f, -24f));

            return item;
        }

        private static RectTransform AddDefaultProfile(
            string name,
            Transform parent,
            float size,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPosition)
        {
            var profile = WordSentenceClickUi.AddCircle(name, parent, new Color(0.88f, 0.89f, 0.91f, 1f));
            SetAnchor(profile.rectTransform, anchor, pivot, new Vector2(size, size), anchoredPosition);

            var head = WordSentenceClickUi.AddCircle(name + " Head", profile.rectTransform, new Color(0.68f, 0.7f, 0.74f, 1f));
            WordSentenceClickUi.Center(head.rectTransform, new Vector2(size * 0.3f, size * 0.3f), new Vector2(0f, size * 0.12f));

            var body = WordSentenceClickUi.AddPillPanel(name + " Body", profile.rectTransform, new Color(0.68f, 0.7f, 0.74f, 1f));
            WordSentenceClickUi.Center(body.rectTransform, new Vector2(size * 0.58f, size * 0.28f), new Vector2(0f, -size * 0.22f));
            return profile.rectTransform;
        }

        private static void SetAnchor(
            RectTransform rect,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 size,
            Vector2 anchoredPosition)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
        }

        private static bool IsClicked(RectTransform rect, Vector2 screenPosition)
        {
            return rect != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null);
        }

        private static bool WasSubmitPressed()
        {
            return Keyboard.current != null &&
                   (Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame);
        }

        private void SubscribeKeyboard()
        {
            if (Keyboard.current == null || _subscribedKeyboard == Keyboard.current)
            {
                return;
            }

            UnsubscribeKeyboard();
            _subscribedKeyboard = Keyboard.current;
            _subscribedKeyboard.onTextInput += HandleTextInput;
        }

        private void UnsubscribeKeyboard()
        {
            if (_subscribedKeyboard == null)
            {
                return;
            }

            _subscribedKeyboard.onTextInput -= HandleTextInput;
            _subscribedKeyboard = null;
        }

        private void HandleTextInput(char character)
        {
            _pendingCharacters.Add(character);
        }

        private void ClearChildren()
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }

            ClearResultWindow();

            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
