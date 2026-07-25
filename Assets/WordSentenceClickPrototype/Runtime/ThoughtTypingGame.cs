using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using SharedMiniGameUi = MyFirst3D.CardPresentation.CardPresentationMiniGameUi;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Thought Typing Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class ThoughtTypingGame : MonoBehaviour
    {
        [SerializeField] private int roundIndex;

        private const float ThoughtRemoveFadeSeconds = 0.55f;
        private const float ThoughtBurstSeconds = 0.52f;

        private readonly List<string> _harmfulThoughts = new List<string>();
        private readonly List<string> _protectedThoughts = new List<string>();
        private readonly List<ActiveThought> _activeThoughts = new List<ActiveThought>();
        private readonly List<char> _pendingCharacters = new List<char>();
        private readonly TwoBeolsikHangulComposer _hangulComposer = new TwoBeolsikHangulComposer();

        private ThoughtTypingRound _round;
        private RectTransform _root;
        private RectTransform _bubble;
        private RectTransform _bubbleBorder;
        private RectTransform _inputRect;
        private Text _timerText;
        private Text _inputText;
        private Text _feedbackText;
        private Text _warningText;
        private Text _resultText;
        private Text _clickMarkerText;
        private Image _inputImage;
        private Image _timerFill;
        private GameObject _warningPanel;
        private GameObject _resultPanel;
        private Canvas _canvas;
        private Camera _eventCamera;
        private Keyboard _subscribedKeyboard;
        private float _remainingTime;
        private float _introRemaining;
        private float _wrongFlashRemaining;
        private float _clickPulseRemaining;
        private float _ignoreCommitUntilTime;
        private string _typedCommitted = string.Empty;
        private string _compositionText = string.Empty;
        private string _ignoredCompositionCommit = string.Empty;
        private string _wrongPreviewText = string.Empty;
        private bool _running;
        private bool _finished;
        private Coroutine _completionRoutine;
        private MiniGameSoundEffects _soundEffects;
        private static Sprite _gaeunThoughtBubbleSprite;
        private static Sprite _uselessThoughtBubbleSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGeneratedSpriteCache()
        {
            _gaeunThoughtBubbleSprite = null;
            _uselessThoughtBubbleSprite = null;
        }

        private static readonly ManualHangulKeyBinding[] ManualHangulKeys =
        {
            new ManualHangulKeyBinding(Key.Q, '\u3142', '\u3143'),
            new ManualHangulKeyBinding(Key.W, '\u3148', '\u3149'),
            new ManualHangulKeyBinding(Key.E, '\u3137', '\u3138'),
            new ManualHangulKeyBinding(Key.R, '\u3131', '\u3132'),
            new ManualHangulKeyBinding(Key.T, '\u3145', '\u3146'),
            new ManualHangulKeyBinding(Key.Y, '\u315b'),
            new ManualHangulKeyBinding(Key.U, '\u3155'),
            new ManualHangulKeyBinding(Key.I, '\u3151'),
            new ManualHangulKeyBinding(Key.O, '\u3150', '\u3152'),
            new ManualHangulKeyBinding(Key.P, '\u3154', '\u3156'),
            new ManualHangulKeyBinding(Key.A, '\u3141'),
            new ManualHangulKeyBinding(Key.S, '\u3134'),
            new ManualHangulKeyBinding(Key.D, '\u3147'),
            new ManualHangulKeyBinding(Key.F, '\u3139'),
            new ManualHangulKeyBinding(Key.G, '\u314e'),
            new ManualHangulKeyBinding(Key.H, '\u3157'),
            new ManualHangulKeyBinding(Key.J, '\u3153'),
            new ManualHangulKeyBinding(Key.K, '\u314f'),
            new ManualHangulKeyBinding(Key.L, '\u3163'),
            new ManualHangulKeyBinding(Key.Z, '\u314b'),
            new ManualHangulKeyBinding(Key.X, '\u314c'),
            new ManualHangulKeyBinding(Key.C, '\u314a'),
            new ManualHangulKeyBinding(Key.V, '\u314d'),
            new ManualHangulKeyBinding(Key.B, '\u3160'),
            new ManualHangulKeyBinding(Key.N, '\u315c'),
            new ManualHangulKeyBinding(Key.M, '\u3161')
        };

        private static readonly Vector2[] LayeredCloudPositions =
        {
            new Vector2(-0.44f, 0.34f),
            new Vector2(-0.12f, 0.38f),
            new Vector2(0.22f, 0.35f),
            new Vector2(0.52f, 0.29f),
            new Vector2(-0.58f, 0.15f),
            new Vector2(-0.28f, 0.17f),
            new Vector2(0.06f, 0.16f),
            new Vector2(0.38f, 0.14f),
            new Vector2(-0.46f, -0.02f),
            new Vector2(-0.12f, -0.04f),
            new Vector2(0.22f, -0.03f),
            new Vector2(0.55f, -0.05f),
            new Vector2(-0.58f, -0.24f),
            new Vector2(-0.28f, -0.25f),
            new Vector2(0.06f, -0.26f),
            new Vector2(0.38f, -0.24f),
            new Vector2(-0.04f, 0.02f),
            new Vector2(0.12f, -0.40f)
        };

        public event Action<string> Completed;

        public void Configure(ThoughtTypingRound round)
        {
            _round = round;
        }

        public void Begin()
        {
            _round ??= ThoughtTypingConfigLoader.Load().GetRound(roundIndex);
            _root = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            _eventCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;

            ClearChildren();
            BuildUi();
            ResetRoundState();
            Canvas.ForceUpdateCanvases();
            UpdateHud();
            SubscribeKeyboard();

            _soundEffects = MiniGameSoundEffects.CreateCute(gameObject);
            _soundEffects.PlayStart();

            _running = true;
            _finished = false;
        }

        private void OnDisable()
        {
            UnsubscribeKeyboard();
        }

        private void OnDestroy()
        {
            UnsubscribeKeyboard();
        }

        private void Update()
        {
            if (!_running || _finished)
            {
                return;
            }

            SubscribeKeyboard();
            UpdateImeCursorPosition();
            AnimateWarning();
            HandlePointerClick();

            if (_introRemaining > 0f)
            {
                _introRemaining -= Time.deltaTime;
                if (_introRemaining <= 0f)
                {
                    _warningPanel.SetActive(false);
                    FillActiveThoughts();
                }

                UpdateHud();
                return;
            }

            _remainingTime -= Time.deltaTime;

            ProcessTextInput();

            if (_wrongFlashRemaining > 0f)
            {
                _wrongFlashRemaining -= Time.deltaTime;
            }

            if (_clickPulseRemaining > 0f)
            {
                _clickPulseRemaining -= Time.deltaTime;
            }

            AnimateThoughts();
            UpdateInputVisuals();

            if (CountActiveThoughts(false) == 0 && !HasRemovingThought(false))
            {
                Finish(true, "쓸데 없는 생각을 모두 없앴습니다.");
            }

            if (_remainingTime <= 0f)
            {
                var onlyFadingBadThoughtsRemain = CountActiveThoughts(false) == 0 && HasRemovingThought(false);
                if (!onlyFadingBadThoughtsRemain)
                {
                    var success = CountActiveThoughts(false) == 0;
                    Finish(success, "제한 시간이 끝났습니다.", !success);
                }
            }

            UpdateHud();
        }

        private void BuildUi()
        {
            SharedMiniGameUi.Stretch(_root, 0f, 0f, 0f, 0f);

            var background = SharedMiniGameUi.AddTitleBackground("Background", _root);
            SharedMiniGameUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var boardColor = new Color(
                SharedMiniGameUi.Card.r,
                SharedMiniGameUi.Card.g,
                SharedMiniGameUi.Card.b,
                0.94f);
            var board = SharedMiniGameUi.AddPanel("Thought Game Board", _root, boardColor, true, true);
            SharedMiniGameUi.Anchor(
                board.rectTransform,
                new Vector2(0.035f, 0.05f),
                new Vector2(0.965f, 0.95f),
                Vector2.zero,
                Vector2.zero);
            var boardBorder = AddUniformBorder("Thought Game Board Border", board.transform);

            var header = SharedMiniGameUi.AddPanel("Header", board.transform, Color.clear);
            SharedMiniGameUi.StretchHorizontalFromTop(header.rectTransform, 28f, 28f, 18f, 142f);

            var titleText = SharedMiniGameUi.AddLogoText(
                "Title",
                header.transform,
                _round.title,
                44,
                TextAnchor.MiddleCenter);
            SharedMiniGameUi.Center(
                titleText.rectTransform,
                new Vector2(900f, 68f),
                new Vector2(0f, 18f));
            titleText.resizeTextForBestFit = false;

            var timerPill = SharedMiniGameUi.AddPanel(
                "Timer Pill",
                header.transform,
                SharedMiniGameUi.SoftPink,
                true);
            SharedMiniGameUi.Anchor(
                timerPill.rectTransform,
                new Vector2(0.82f, 0.39f),
                new Vector2(0.975f, 0.92f),
                Vector2.zero,
                Vector2.zero);

            _timerText = SharedMiniGameUi.AddText(
                "Timer",
                timerPill.transform,
                "00:30",
                31,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.LogoOutline,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_timerText.rectTransform, 10f, 10f, 4f, 18f);
            _timerText.resizeTextForBestFit = false;

            var timerFrame = SharedMiniGameUi.AddPanel(
                "Thought Timer Gauge",
                timerPill.transform,
                SharedMiniGameUi.Card,
                true);
            SharedMiniGameUi.StretchHorizontalFromBottom(timerFrame.rectTransform, 14f, 14f, 9f, 9f);

            _timerFill = SharedMiniGameUi.AddPanel(
                "Thought Timer Gauge Fill",
                timerFrame.transform,
                SharedMiniGameUi.Accent,
                true);
            _timerFill.rectTransform.anchorMin = Vector2.zero;
            _timerFill.rectTransform.anchorMax = Vector2.one;
            _timerFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _timerFill.rectTransform.offsetMin = Vector2.zero;
            _timerFill.rectTransform.offsetMax = Vector2.zero;

            var instruction = SharedMiniGameUi.AddText(
                "Instruction",
                header.transform,
                _round.instruction,
                26,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Muted,
                FontStyle.Bold);
            SharedMiniGameUi.Center(
                instruction.rectTransform,
                new Vector2(1040f, 44f),
                new Vector2(0f, -44f));
            instruction.resizeTextForBestFit = false;

            var bubbleImage = SharedMiniGameUi.AddPanel(
                "Thought Bubble",
                board.transform,
                SharedMiniGameUi.Card,
                true);
            _bubble = bubbleImage.rectTransform;
            SharedMiniGameUi.Stretch(_bubble, 28f, 28f, 166f, 174f);
            _bubble.gameObject.AddComponent<RectMask2D>();
            _bubbleBorder = AddUniformBorder("Thought Bubble Border", _bubble);

            if (!string.IsNullOrWhiteSpace(_round.bubbleText))
            {
                var bubbleCaption = SharedMiniGameUi.AddText(
                    "Bubble Caption",
                    _bubble,
                    _round.bubbleText,
                    34,
                    TextAnchor.UpperCenter,
                    SharedMiniGameUi.Ink,
                    FontStyle.Bold);
                SharedMiniGameUi.StretchHorizontalFromTop(bubbleCaption.rectTransform, 36f, 36f, 18f, 48f);
            }

            _clickMarkerText = SharedMiniGameUi.AddText(
                "Click Marker",
                _bubble,
                "선택됨",
                20,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Accent,
                FontStyle.Bold);
            SharedMiniGameUi.Center(_clickMarkerText.rectTransform, new Vector2(180f, 42f), Vector2.zero);
            _clickMarkerText.gameObject.SetActive(false);

            var inputPanel = SharedMiniGameUi.AddPanel(
                "Typing Panel",
                board.transform,
                SharedMiniGameUi.Card,
                true);
            SharedMiniGameUi.StretchHorizontalFromBottom(inputPanel.rectTransform, 28f, 28f, 28f, 122f);

            _inputImage = SharedMiniGameUi.AddPanel(
                "Typing Input Display",
                inputPanel.transform,
                SharedMiniGameUi.SoftPink,
                true);
            _inputRect = _inputImage.rectTransform;
            SharedMiniGameUi.Stretch(_inputRect, 24f, 650f, 20f, 16f);

            _inputText = SharedMiniGameUi.AddText(
                "Input Text",
                _inputRect,
                string.Empty,
                30,
                TextAnchor.MiddleLeft,
                SharedMiniGameUi.Ink,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_inputText.rectTransform, 18f, 18f, 4f, 4f);
            _inputText.resizeTextForBestFit = false;

            _feedbackText = SharedMiniGameUi.AddText(
                "Feedback",
                inputPanel.transform,
                "입력 후 Enter로 확인",
                22,
                TextAnchor.MiddleRight,
                SharedMiniGameUi.Muted);
            SharedMiniGameUi.Stretch(_feedbackText.rectTransform, 1130f, 24f, 20f, 16f);
            AddUniformBorder("Typing Panel Border", inputPanel.transform).SetAsLastSibling();

            var warningImage = SharedMiniGameUi.AddPanel(
                "Warning Panel",
                _root,
                new Color(0.22f, 0.12f, 0.18f, 0.12f));
            _warningPanel = warningImage.gameObject;
            SharedMiniGameUi.Stretch(warningImage.rectTransform, 0f, 0f, 0f, 0f);

            var warningCard = SharedMiniGameUi.AddPanel(
                "Warning Card",
                warningImage.transform,
                SharedMiniGameUi.Card,
                true,
                true);
            SharedMiniGameUi.Center(warningCard.rectTransform, new Vector2(980f, 230f), Vector2.zero);

            _warningText = SharedMiniGameUi.AddText(
                "Warning Text",
                warningCard.transform,
                _round.warningText,
                38,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Accent,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_warningText.rectTransform, 50f, 50f, 34f, 34f);
            _warningText.resizeTextForBestFit = false;
            AddUniformBorder("Warning Card Border", warningCard.transform).SetAsLastSibling();

            var resultImage = SharedMiniGameUi.AddPanel(
                "Result Panel",
                board.transform,
                SharedMiniGameUi.Card,
                true,
                true);
            _resultPanel = resultImage.gameObject;
            SharedMiniGameUi.Center(resultImage.rectTransform, new Vector2(660f, 240f), Vector2.zero);
            _resultPanel.SetActive(false);

            _resultText = SharedMiniGameUi.AddText(
                "Result Text",
                resultImage.transform,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Ink,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_resultText.rectTransform, 34f, 34f, 34f, 34f);
            _resultText.resizeTextForBestFit = false;
            AddUniformBorder("Result Panel Border", resultImage.transform).SetAsLastSibling();

            boardBorder.SetAsLastSibling();
        }

        private static RectTransform AddUniformBorder(string name, Transform parent)
        {
            var border = SharedMiniGameUi.AddRoundedBorder(name, parent, SharedMiniGameUi.Border);
            SharedMiniGameUi.Stretch(border.rectTransform, 0f, 0f, 0f, 0f);
            border.raycastTarget = false;
            return border.rectTransform;
        }

        private void ResetRoundState()
        {
            _remainingTime = Mathf.Max(5f, _round.timeLimitSeconds);
            _introRemaining = 1.25f;
            _wrongFlashRemaining = 0f;
            _clickPulseRemaining = 0f;
            _ignoreCommitUntilTime = 0f;
            _typedCommitted = string.Empty;
            _compositionText = string.Empty;
            _ignoredCompositionCommit = string.Empty;
            _wrongPreviewText = string.Empty;
            _hangulComposer.Reset();
            _activeThoughts.Clear();
            _harmfulThoughts.Clear();
            _protectedThoughts.Clear();
            _harmfulThoughts.AddRange(_round.GetHarmfulThoughts());
            _protectedThoughts.AddRange(_round.GetProtectedThoughts());

            if (_harmfulThoughts.Count == 0)
            {
                _harmfulThoughts.Add("\uc7a1\uc0dd\uac01");
            }

            if (_protectedThoughts.Count == 0)
            {
                _protectedThoughts.Add("\uc9d1\uc911");
            }
        }

        private void HandlePointerClick()
        {
            if (!WordSentenceClickUi.TryGetPrimaryClick(out var screenPosition))
            {
                return;
            }

            var clickedInput = _inputRect != null &&
                               RectTransformUtility.RectangleContainsScreenPoint(_inputRect, screenPosition, _eventCamera);
            var clickedBubble = _bubble != null &&
                                RectTransformUtility.RectangleContainsScreenPoint(_bubble, screenPosition, _eventCamera);

            if (clickedInput || clickedBubble)
            {
                _clickPulseRemaining = 0.35f;
                _feedbackText.text = "입력 영역 선택됨";
            }
        }

        private ActiveThought FindClickedThought(Vector2 screenPosition)
        {
            for (var i = _activeThoughts.Count - 1; i >= 0; i--)
            {
                var thought = _activeThoughts[i];
                if (!thought.isRemoving &&
                    thought.rectTransform != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(thought.rectTransform, screenPosition, _eventCamera))
                {
                    return thought;
                }
            }

            return null;
        }

        private void ProcessTextInput()
        {
            if (ShouldUseManualHangulInput())
            {
                ProcessManualHangulInput();
                _pendingCharacters.Clear();
                return;
            }

            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && _typedCommitted.Length > 0)
            {
                _typedCommitted = _typedCommitted.Substring(0, _typedCommitted.Length - 1);
                ClearWrongFlashAfterEdit();
            }

            for (var i = 0; i < _pendingCharacters.Count; i++)
            {
                var character = _pendingCharacters[i];
                if (char.IsControl(character))
                {
                    continue;
                }

                if (ShouldIgnoreCommittedCharacter(character))
                {
                    continue;
                }

                _typedCommitted += character;
                ClearWrongFlashAfterEdit();
            }

            if (WasSubmitPressed())
            {
                SubmitCurrentInput();
            }

            _pendingCharacters.Clear();
        }

        private void ProcessManualHangulInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                if (!_hangulComposer.Backspace() && _typedCommitted.Length > 0)
                {
                    _typedCommitted = _typedCommitted.Substring(0, _typedCommitted.Length - 1);
                }

                ClearWrongFlashAfterEdit();
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _typedCommitted += _hangulComposer.Type(' ');
                ClearWrongFlashAfterEdit();
            }

            var shiftPressed = keyboard.shiftKey.isPressed;
            for (var i = 0; i < ManualHangulKeys.Length; i++)
            {
                var binding = ManualHangulKeys[i];
                if (!keyboard[binding.key].wasPressedThisFrame)
                {
                    continue;
                }

                _typedCommitted += _hangulComposer.Type(binding.GetJamo(shiftPressed));
                ClearWrongFlashAfterEdit();
            }

            if (WasSubmitPressed())
            {
                SubmitCurrentInput();
            }
        }

        private bool ShouldIgnoreCommittedCharacter(char character)
        {
            if (string.IsNullOrEmpty(_ignoredCompositionCommit) || Time.unscaledTime > _ignoreCommitUntilTime)
            {
                _ignoredCompositionCommit = string.Empty;
                return false;
            }

            if (_ignoredCompositionCommit[0] != character)
            {
                return false;
            }

            _ignoredCompositionCommit = _ignoredCompositionCommit.Substring(1);
            return true;
        }

        private void SubmitCurrentInput()
        {
            if (_activeThoughts.Count == 0)
            {
                return;
            }

            var liveText = GetLiveInputText().Trim();
            if (string.IsNullOrWhiteSpace(liveText))
            {
                _feedbackText.text = "쓸데 없는 생각을 입력한 뒤 Enter";
                return;
            }

            var matchedThought = FindActiveThought(liveText);
            ResetTypedInput();
            _wrongPreviewText = string.Empty;

            if (matchedThought == null)
            {
                _soundEffects?.PlayMistake();
                _wrongFlashRemaining = 0.32f;
                ApplyMistakeTimePenalty();
                _feedbackText.text = "일치하는 문장 없음. 시간 감소.";
                return;
            }

            if (matchedThought.isProtected)
            {
                _soundEffects?.PlayMistake();
                _wrongFlashRemaining = 0.32f;
                ApplyMistakeTimePenalty();
                SpawnThoughtBurst(matchedThought, "시간 감소", SharedMiniGameUi.Failure);
                _feedbackText.text = "가은에 대한 생각입니다. 시간 감소.";
                RemoveActiveThought(matchedThought);
                return;
            }

            _soundEffects?.PlayAction();
            SpawnThoughtBurst(matchedThought, "없앴다!", SharedMiniGameUi.Success);
            RemoveActiveThought(matchedThought);
            _feedbackText.text = "쓸데 없는 생각을 없앴습니다.";
        }

        private void ApplyMistakeTimePenalty()
        {
            var penalty = Mathf.Max(0f, _round.mistakePenaltySeconds);
            if (penalty <= 0f)
            {
                return;
            }

            _remainingTime = Mathf.Max(0f, _remainingTime - penalty);
        }

        private ActiveThought FindActiveThought(string word)
        {
            for (var i = _activeThoughts.Count - 1; i >= 0; i--)
            {
                if (!_activeThoughts[i].isRemoving && _activeThoughts[i].word == word)
                {
                    return _activeThoughts[i];
                }
            }

            return null;
        }

        private bool ShouldUseManualHangulInput()
        {
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                var word = _activeThoughts[i].word;
                for (var j = 0; j < word.Length; j++)
                {
                    if (TwoBeolsikHangulComposer.IsHangul(word[j]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void FillActiveThoughts()
        {
            if (_finished || _introRemaining > 0f || _bubble == null)
            {
                return;
            }

            if (_activeThoughts.Count > 0)
            {
                return;
            }

            var targetCount = Mathf.Clamp(_round.simultaneousThoughtCount, 3, 18);
            var harmfulAvailable = CountUniqueThoughts(_harmfulThoughts);
            var protectedAvailable = CountUniqueThoughts(_protectedThoughts);
            var harmfulTarget = harmfulAvailable > 0 ? Mathf.Min(harmfulAvailable, Mathf.Max(1, Mathf.CeilToInt(targetCount * 0.67f))) : 0;
            var protectedTarget = protectedAvailable > 0 ? Mathf.Min(protectedAvailable, targetCount - harmfulTarget) : 0;
            if (protectedTarget <= 0 && harmfulAvailable > 0)
            {
                harmfulTarget = Mathf.Min(harmfulAvailable, targetCount);
            }

            var spareCount = targetCount - harmfulTarget - protectedTarget;
            while (spareCount > 0 && harmfulTarget < harmfulAvailable)
            {
                harmfulTarget++;
                spareCount--;
            }

            while (spareCount > 0 && protectedTarget < protectedAvailable)
            {
                protectedTarget++;
                spareCount--;
            }

            var spawnTypes = new List<bool>();
            for (var i = 0; i < harmfulTarget; i++)
            {
                spawnTypes.Add(false);
            }

            for (var i = 0; i < protectedTarget; i++)
            {
                spawnTypes.Add(true);
            }

            for (var i = spawnTypes.Count - 1; i > 0; i--)
            {
                var swapIndex = UnityEngine.Random.Range(0, i + 1);
                (spawnTypes[i], spawnTypes[swapIndex]) = (spawnTypes[swapIndex], spawnTypes[i]);
            }

            for (var i = 0; i < spawnTypes.Count; i++)
            {
                SpawnActiveThought(spawnTypes[i]);
            }
        }

        private void SpawnActiveThought(bool useProtected)
        {
            var source = useProtected ? _protectedThoughts : _harmfulThoughts;
            if (source.Count == 0)
            {
                source = _harmfulThoughts.Count > 0 ? _harmfulThoughts : _protectedThoughts;
                useProtected = source == _protectedThoughts;
            }

            if (source.Count == 0)
            {
                return;
            }

            var fontSize = Mathf.Clamp(_round.wordFontSize, 24, 54);
            var word = PickUnusedThought(source);
            if (string.IsNullOrWhiteSpace(word))
            {
                return;
            }
            var cloudRect = WordSentenceClickUi.AddRect(
                (useProtected ? "Protected Cloud - " : "Harmful Cloud - ") + word,
                _bubble);
            cloudRect.anchorMin = new Vector2(0.5f, 0.5f);
            cloudRect.anchorMax = new Vector2(0.5f, 0.5f);
            cloudRect.pivot = new Vector2(0.5f, 0.5f);
            var bounds = _bubble.rect;
            var cloudWidth = Mathf.Clamp(240f + word.Length * fontSize * 1.02f, 420f, Mathf.Min(760f, bounds.width * 0.56f));
            var cloudHeight = Mathf.Clamp(130f + Mathf.Ceil(word.Length / 8f) * 26f, 160f, 240f);
            cloudRect.sizeDelta = new Vector2(
                cloudWidth,
                cloudHeight);

            var cloudImage = cloudRect.gameObject.AddComponent<Image>();
            cloudImage.sprite = GetThoughtBubbleSprite(useProtected);
            cloudImage.type = Image.Type.Simple;
            cloudImage.preserveAspect = false;
            cloudImage.color = WithAlpha(Color.white, 0f);
            cloudImage.raycastTarget = false;

            var text = SharedMiniGameUi.AddText(
                (useProtected ? "Protected Thought - " : "Harmful Thought - ") + word,
                cloudRect,
                word,
                fontSize,
                TextAnchor.MiddleCenter,
                GetThoughtColor(useProtected, 0f),
                FontStyle.Bold);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.08f;
            SharedMiniGameUi.Stretch(text.rectTransform, 42f, 42f, 28f, 34f);
            text.resizeTextForBestFit = false;

            var thought = new ActiveThought
            {
                word = word,
                isProtected = useProtected,
                text = text,
                cloudImage = cloudImage,
                rectTransform = cloudRect,
                position = FindOpenThoughtPosition(cloudRect.sizeDelta),
                phase = UnityEngine.Random.Range(0f, 20f),
                driftAmplitude = new Vector2(UnityEngine.Random.Range(10f, 22f), UnityEngine.Random.Range(6f, 14f)),
                driftSpeed = UnityEngine.Random.Range(0.45f, 0.82f)
            };

            cloudRect.anchoredPosition = thought.position;
            _activeThoughts.Add(thought);
            _bubbleBorder?.SetAsLastSibling();
        }

        private bool HasActiveThought(string word)
        {
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                if (_activeThoughts[i].word == word)
                {
                    return true;
                }
            }

            return false;
        }

        private int CountUniqueThoughts(List<string> source)
        {
            if (source == null || source.Count == 0)
            {
                return 0;
            }

            var uniqueWords = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < source.Count; i++)
            {
                var word = source[i];
                if (!string.IsNullOrWhiteSpace(word))
                {
                    uniqueWords.Add(word.Trim());
                }
            }

            return uniqueWords.Count;
        }

        private string PickUnusedThought(List<string> source)
        {
            if (source == null || source.Count == 0)
            {
                return string.Empty;
            }

            var usedWords = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                if (!_activeThoughts[i].isRemoving && !string.IsNullOrWhiteSpace(_activeThoughts[i].word))
                {
                    usedWords.Add(_activeThoughts[i].word);
                }
            }

            var candidates = new List<string>();
            for (var i = 0; i < source.Count; i++)
            {
                var word = source[i];
                if (!string.IsNullOrWhiteSpace(word) && !usedWords.Contains(word.Trim()))
                {
                    candidates.Add(word.Trim());
                }
            }

            return candidates.Count > 0
                ? candidates[UnityEngine.Random.Range(0, candidates.Count)]
                : string.Empty;
        }

        private Vector2 FindOpenThoughtPosition(Vector2 size)
        {
            var bounds = _bubble.rect;
            var fallback = bounds.center;
            for (var attempt = 0; attempt < LayeredCloudPositions.Length; attempt++)
            {
                var index = (_activeThoughts.Count + attempt) % LayeredCloudPositions.Length;
                var normalized = LayeredCloudPositions[index];
                var jitter = new Vector2(
                    UnityEngine.Random.Range(-14f, 14f),
                    UnityEngine.Random.Range(-10f, 10f));
                var candidate = ClampThoughtPosition(bounds.center + new Vector2(bounds.width * normalized.x, bounds.height * normalized.y) + jitter, size);
                if (attempt == 0)
                {
                    fallback = candidate;
                }

                if (!HasHeavyThoughtOverlap(candidate, size))
                {
                    return candidate;
                }
            }

            return fallback;
        }

        private Vector2 ClampThoughtPosition(Vector2 position, Vector2 size)
        {
            var bounds = _bubble.rect;
            var halfSize = size * 0.5f;
            position.x = Mathf.Clamp(position.x, bounds.xMin + halfSize.x + 14f, bounds.xMax - halfSize.x - 14f);
            position.y = Mathf.Clamp(position.y, bounds.yMin + halfSize.y + 14f, bounds.yMax - halfSize.y - 14f);
            return position;
        }

        private bool HasHeavyThoughtOverlap(Vector2 position, Vector2 size)
        {
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                var other = _activeThoughts[i];
                if (other.rectTransform == null || other.isRemoving)
                {
                    continue;
                }

                var otherSize = other.rectTransform.sizeDelta;
                var minX = (size.x + otherSize.x) * 0.24f;
                var minY = (size.y + otherSize.y) * 0.24f;
                if (Mathf.Abs(position.x - other.position.x) < minX &&
                    Mathf.Abs(position.y - other.position.y) < minY)
                {
                    return true;
                }
            }

            return false;
        }

        private void AnimateThoughts()
        {
            for (var i = _activeThoughts.Count - 1; i >= 0; i--)
            {
                var thought = _activeThoughts[i];
                if (thought.text == null || thought.rectTransform == null)
                {
                    continue;
                }

                if (thought.isRemoving)
                {
                    thought.removeAge += Time.deltaTime;
                    var removeT = Smooth01(thought.removeAge / ThoughtRemoveFadeSeconds);
                    var removeAlpha = 1f - removeT;
                    var removeScale = Mathf.Lerp(1.04f, 0.62f, removeT);

                    thought.text.color = GetThoughtColor(thought.isProtected, removeAlpha);
                    if (thought.cloudImage != null)
                    {
                        thought.cloudImage.color = WithAlpha(Color.white, removeAlpha);
                    }

                    thought.rectTransform.localScale = new Vector3(removeScale, removeScale, 1f);
                    if (removeT >= 1f)
                    {
                        DestroyActiveThoughtAt(i);
                    }

                    continue;
                }

                thought.age += Time.deltaTime;
                var fadeIn = Mathf.Max(0.05f, _round.fadeInSeconds);
                var t = Smooth01(thought.age / fadeIn);
                var alpha = t;
                var pulse = Mathf.Sin(Time.time * 3.6f + thought.phase) * 0.02f;
                var scale = Mathf.Lerp(0.72f, 1.04f, t) + pulse;
                var drift = new Vector2(
                    Mathf.Sin(Time.time * thought.driftSpeed + thought.phase) * thought.driftAmplitude.x,
                    Mathf.Cos(Time.time * thought.driftSpeed * 0.83f + thought.phase * 1.37f) * thought.driftAmplitude.y);

                alpha = Mathf.Clamp01(alpha);

                thought.text.color = GetThoughtColor(thought.isProtected, alpha);
                if (thought.cloudImage != null)
                {
                    thought.cloudImage.color = WithAlpha(Color.white, alpha);
                }

                thought.rectTransform.localScale = new Vector3(scale, scale, 1f);
                thought.rectTransform.anchoredPosition = ClampThoughtPosition(thought.position + drift, thought.rectTransform.sizeDelta);
            }

            if (_clickMarkerText != null && _clickMarkerText.gameObject.activeSelf)
            {
                var markerAlpha = Mathf.Clamp01(_clickPulseRemaining / 0.35f);
                _clickMarkerText.color = WithAlpha(SharedMiniGameUi.Accent, markerAlpha);
                if (_clickPulseRemaining <= 0f)
                {
                    _clickMarkerText.gameObject.SetActive(false);
                }
            }
        }

        private void RemoveActiveThought(ActiveThought thought)
        {
            var index = _activeThoughts.IndexOf(thought);
            if (index >= 0)
            {
                RemoveActiveThoughtAt(index);
            }
        }

        private void RemoveActiveThoughtAt(int index)
        {
            var thought = _activeThoughts[index];
            if (thought.isRemoving)
            {
                return;
            }

            thought.isRemoving = true;
            thought.removeAge = 0f;
            if (thought.text != null)
            {
                thought.text.raycastTarget = false;
            }

            if (thought.cloudImage != null)
            {
                thought.cloudImage.raycastTarget = false;
            }
        }

        private void DestroyActiveThoughtAt(int index)
        {
            var thought = _activeThoughts[index];
            if (thought.rectTransform != null)
            {
                Destroy(thought.rectTransform.gameObject);
            }

            _activeThoughts.RemoveAt(index);
        }

        private void AnimateWarning()
        {
            if (_warningPanel == null || !_warningPanel.activeSelf || _warningText == null)
            {
                return;
            }

            var pulse = 1f + Mathf.Sin(Time.unscaledTime * 18f) * 0.065f;
            _warningText.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void UpdateHud()
        {
            if (_timerText != null)
            {
                var seconds = Mathf.CeilToInt(Mathf.Max(0f, _remainingTime));
                _timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }

            if (_timerFill != null)
            {
                var normalizedTime = Mathf.Clamp01(_remainingTime / Mathf.Max(0.01f, _round.timeLimitSeconds));
                _timerFill.rectTransform.anchorMax = new Vector2(normalizedTime, 1f);
                _timerFill.color = normalizedTime < 0.28f
                    ? SharedMiniGameUi.Failure
                    : SharedMiniGameUi.Accent;
            }

            if (_inputText != null)
            {
                var visibleText = GetVisibleTypedText();
                _inputText.text = string.IsNullOrEmpty(visibleText) ? "_" : EscapeRichText(visibleText);
                _inputText.color = _wrongFlashRemaining > 0f
                    ? SharedMiniGameUi.LogoIvory
                    : SharedMiniGameUi.Ink;
            }

        }

        private void UpdateInputVisuals()
        {
            if (_inputImage == null)
            {
                return;
            }

            if (_wrongFlashRemaining > 0f)
            {
                _inputImage.color = SharedMiniGameUi.Failure;
                return;
            }

            _inputImage.color = _clickPulseRemaining > 0f
                ? SharedMiniGameUi.MainPink
                : SharedMiniGameUi.SoftPink;
        }

        private int CountActiveThoughts(bool protectedThought)
        {
            var count = 0;
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                if (!_activeThoughts[i].isRemoving && _activeThoughts[i].isProtected == protectedThought)
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasRemovingThought(bool protectedThought)
        {
            for (var i = 0; i < _activeThoughts.Count; i++)
            {
                if (_activeThoughts[i].isRemoving && _activeThoughts[i].isProtected == protectedThought)
                {
                    return true;
                }
            }

            return false;
        }

        private void Finish(bool success, string detail, bool timedOut = false)
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            _running = false;
            if (success)
            {
                _soundEffects?.PlaySuccess();
            }
            else if (timedOut)
            {
                _soundEffects?.PlayTimeout();
            }
            else
            {
                _soundEffects?.PlayMistake();
            }

            _resultPanel.SetActive(true);
            _resultText.text = success
                ? $"성공\n{detail}"
                : $"실패\n{detail}";
            _resultText.color = success ? SharedMiniGameUi.Success : SharedMiniGameUi.Failure;

            var resultKey = success ? _round.successResultKey : _round.failureResultKey;
            _completionRoutine = StartCoroutine(CompleteAfterDelay(resultKey));
        }

        private void SpawnThoughtBurst(ActiveThought thought, string value, Color color)
        {
            if (_bubble == null || thought == null || thought.rectTransform == null)
            {
                return;
            }

            var burst = SharedMiniGameUi.AddText(
                "Thought Burst",
                _bubble,
                value,
                30,
                TextAnchor.MiddleCenter,
                color,
                FontStyle.Bold);
            burst.raycastTarget = false;
            SharedMiniGameUi.Center(burst.rectTransform, new Vector2(220f, 58f), thought.rectTransform.anchoredPosition);
            burst.resizeTextForBestFit = false;
            _bubbleBorder?.SetAsLastSibling();
            StartCoroutine(AnimateThoughtBurst(burst, color));
        }

        private static IEnumerator AnimateThoughtBurst(Text burst, Color color)
        {
            if (burst == null)
            {
                yield break;
            }

            var rect = burst.rectTransform;
            var startPosition = rect.anchoredPosition;
            var elapsed = 0f;
            while (elapsed < ThoughtBurstSeconds && burst != null)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / ThoughtBurstSeconds);
                rect.anchoredPosition = startPosition + new Vector2(0f, 42f * t);
                rect.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.86f, t);
                burst.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            if (burst != null)
            {
                Destroy(burst.gameObject);
            }
        }

        private IEnumerator CompleteAfterDelay(string resultKey)
        {
            yield return new WaitForSeconds(0.85f);
            Completed?.Invoke(resultKey);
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
            _subscribedKeyboard.onIMECompositionChange += HandleCompositionChange;
            _subscribedKeyboard.SetIMEEnabled(true);
        }

        private void UnsubscribeKeyboard()
        {
            if (_subscribedKeyboard == null)
            {
                return;
            }

            _subscribedKeyboard.onTextInput -= HandleTextInput;
            _subscribedKeyboard.onIMECompositionChange -= HandleCompositionChange;
            _subscribedKeyboard.SetIMEEnabled(false);
            _subscribedKeyboard = null;
            _compositionText = string.Empty;
            _hangulComposer.Reset();
        }

        private void HandleTextInput(char character)
        {
            _pendingCharacters.Add(character);
        }

        private void HandleCompositionChange(IMECompositionString composition)
        {
            if (ShouldUseManualHangulInput())
            {
                return;
            }

            _compositionText = composition.ToString();
        }

        private string GetVisibleTypedText()
        {
            var visibleText = GetLiveInputText();
            if (!string.IsNullOrEmpty(visibleText))
            {
                return visibleText;
            }

            return _wrongFlashRemaining > 0f ? _wrongPreviewText : string.Empty;
        }

        private string GetLiveInputText()
        {
            return _typedCommitted + GetCompositionString();
        }

        private void ResetTypedInput()
        {
            _typedCommitted = string.Empty;
            _compositionText = string.Empty;
            _hangulComposer.Reset();
        }

        private bool WasSubmitPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame);
        }

        private void ClearWrongFlashAfterEdit()
        {
            if (_wrongFlashRemaining <= 0f)
            {
                return;
            }

            _wrongFlashRemaining = 0f;
            _wrongPreviewText = string.Empty;
            _feedbackText.text = "수정 후 Enter";
        }

        private void UpdateImeCursorPosition()
        {
            if (_subscribedKeyboard == null || _inputRect == null)
            {
                return;
            }

            var position = RectTransformUtility.WorldToScreenPoint(_eventCamera, _inputRect.position);
            position.y = Screen.height - position.y;
            _subscribedKeyboard.SetIMECursorPosition(position);
        }

        private void ClearChildren()
        {
            if (_completionRoutine != null)
            {
                StopCoroutine(_completionRoutine);
                _completionRoutine = null;
            }

            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private string GetCompositionString()
        {
            if (ShouldUseManualHangulInput())
            {
                return _hangulComposer.CompositionText;
            }

            if (!string.IsNullOrEmpty(_compositionText))
            {
                return _compositionText;
            }

            try
            {
                return UnityEngine.Input.compositionString ?? string.Empty;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
        }

        private static float Smooth01(float value)
        {
            var t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        private static string EscapeRichText(string value)
        {
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        private static Color GetThoughtColor(bool isProtected, float alpha)
        {
            return WithAlpha(
                isProtected ? SharedMiniGameUi.DeepPink : SharedMiniGameUi.Muted,
                alpha);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static Sprite GetThoughtBubbleSprite(bool isProtected)
        {
            var cachedSprite = isProtected ? _gaeunThoughtBubbleSprite : _uselessThoughtBubbleSprite;
            if (cachedSprite != null && cachedSprite.texture != null)
            {
                return cachedSprite;
            }

            var fill = isProtected ? SharedMiniGameUi.Card : SharedMiniGameUi.Disabled;
            var createdSprite = CreateThoughtBubbleSprite(fill, isProtected ? "Gaeun" : "Useless");
            if (isProtected)
            {
                _gaeunThoughtBubbleSprite = createdSprite;
            }
            else
            {
                _uselessThoughtBubbleSprite = createdSprite;
            }

            return createdSprite;
        }

        private static Sprite CreateThoughtBubbleSprite(Color fill, string roleName)
        {
            const int width = 1024;
            const int height = 512;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = roleName + " Thought Bubble",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color[width * height];
            var outline = SharedMiniGameUi.Border;
            var clear = new Color(outline.r, outline.g, outline.b, 0f);
            const int samplesPerAxis = 2;
            const float sampleCount = samplesPerAxis * samplesPerAxis;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var pixelIndex = y * width + x;
                    var outerCoverage = 0f;
                    var innerCoverage = 0f;
                    for (var sampleY = 0; sampleY < samplesPerAxis; sampleY++)
                    {
                        for (var sampleX = 0; sampleX < samplesPerAxis; sampleX++)
                        {
                            var px = ((x + (sampleX + 0.5f) / samplesPerAxis) / width) * 2f - 1f;
                            var py = ((y + (sampleY + 0.5f) / samplesPerAxis) / height) * 2f - 1f;
                            var point = new Vector2(px, py);
                            if (IsThoughtBubblePixel(point, 1f))
                            {
                                outerCoverage += 1f;
                            }

                            if (IsThoughtBubblePixel(point, 0.92f))
                            {
                                innerCoverage += 1f;
                            }
                        }
                    }

                    outerCoverage /= sampleCount;
                    innerCoverage /= sampleCount;
                    if (outerCoverage <= 0f)
                    {
                        pixels[pixelIndex] = clear;
                    }
                    else
                    {
                        var fillWeight = Mathf.Clamp01(innerCoverage / outerCoverage);
                        var visibleColor = Color.Lerp(outline, fill, fillWeight);
                        pixels[pixelIndex] = new Color(
                            visibleColor.r,
                            visibleColor.g,
                            visibleColor.b,
                            outerCoverage);
                    }
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static bool IsThoughtBubblePixel(Vector2 point, float scale)
        {
            return InsideEllipse(point, new Vector2(0f, -0.02f), new Vector2(0.72f, 0.48f) * scale) ||
                   InsideEllipse(point, new Vector2(-0.48f, 0.02f), new Vector2(0.28f, 0.34f) * scale) ||
                   InsideEllipse(point, new Vector2(-0.27f, 0.30f), new Vector2(0.28f, 0.30f) * scale) ||
                   InsideEllipse(point, new Vector2(0f, 0.38f), new Vector2(0.34f, 0.28f) * scale) ||
                   InsideEllipse(point, new Vector2(0.31f, 0.28f), new Vector2(0.30f, 0.30f) * scale) ||
                   InsideEllipse(point, new Vector2(0.51f, -0.01f), new Vector2(0.27f, 0.32f) * scale) ||
                   InsideEllipse(point, new Vector2(-0.28f, -0.33f), new Vector2(0.34f, 0.22f) * scale) ||
                   InsideEllipse(point, new Vector2(0.24f, -0.34f), new Vector2(0.36f, 0.23f) * scale);
        }

        private static bool InsideEllipse(Vector2 point, Vector2 center, Vector2 radius)
        {
            if (radius.x <= 0f || radius.y <= 0f)
            {
                return false;
            }

            var x = (point.x - center.x) / radius.x;
            var y = (point.y - center.y) / radius.y;
            return (x * x) + (y * y) <= 1f;
        }
    }

    internal sealed class ActiveThought
    {
        public string word;
        public bool isProtected;
        public Text text;
        public Image cloudImage;
        public RectTransform rectTransform;
        public Vector2 position;
        public Vector2 driftAmplitude;
        public float age;
        public float phase;
        public float driftSpeed;
        public float removeAge;
        public bool isRemoving;
    }

    internal readonly struct ManualHangulKeyBinding
    {
        public readonly Key key;
        private readonly char _normal;
        private readonly char _shifted;

        public ManualHangulKeyBinding(Key key, char normal, char shifted = '\0')
        {
            this.key = key;
            _normal = normal;
            _shifted = shifted == '\0' ? normal : shifted;
        }

        public char GetJamo(bool shifted)
        {
            return shifted ? _shifted : _normal;
        }
    }

    internal sealed class TwoBeolsikHangulComposer
    {
        private int _lead = -1;
        private int _vowel = -1;
        private int _trail;

        public string CompositionText
        {
            get
            {
                if (_lead >= 0 && _vowel >= 0)
                {
                    return new string(ComposeSyllable(_lead, _vowel, _trail), 1);
                }

                if (_lead >= 0)
                {
                    return new string(LeadToJamo(_lead), 1);
                }

                return _vowel >= 0 ? new string(VowelToJamo(_vowel), 1) : string.Empty;
            }
        }

        public string Type(char jamo)
        {
            if (TryGetLeadIndex(jamo, out var lead))
            {
                return TypeConsonant(lead);
            }

            if (TryGetVowelIndex(jamo, out var vowel))
            {
                return TypeVowel(vowel);
            }

            return FlushComposition() + jamo;
        }

        public bool Backspace()
        {
            if (_trail != 0)
            {
                if (TrySplitTrail(_trail, out var firstTrail, out _))
                {
                    _trail = firstTrail;
                }
                else
                {
                    _trail = 0;
                }

                return true;
            }

            if (_vowel >= 0)
            {
                if (TrySplitVowel(_vowel, out var firstVowel))
                {
                    _vowel = firstVowel;
                }
                else
                {
                    _vowel = -1;
                }

                return true;
            }

            if (_lead >= 0)
            {
                _lead = -1;
                return true;
            }

            return false;
        }

        public bool CanMatchStartOf(string expected)
        {
            if (_lead < 0 && _vowel < 0)
            {
                return true;
            }

            if (string.IsNullOrEmpty(expected))
            {
                return false;
            }

            if (!TryDecomposeSyllable(expected[0], out var expectedLead, out var expectedVowel, out var expectedTrail))
            {
                return expected.StartsWith(CompositionText, StringComparison.Ordinal);
            }

            if (_lead < 0)
            {
                return expected[0] == VowelToJamo(_vowel);
            }

            if (_lead != expectedLead)
            {
                return false;
            }

            if (_vowel < 0)
            {
                return true;
            }

            if (!VowelCanBecome(_vowel, expectedVowel))
            {
                return false;
            }

            if (_trail == 0)
            {
                return true;
            }

            if (_trail == expectedTrail || TrailCanBecome(_trail, expectedTrail))
            {
                return true;
            }

            if (expected.Length > 1 &&
                TryDecomposeSyllable(expected[1], out var nextLead, out _, out _))
            {
                if (expectedTrail == 0 && TrailCanMoveToLead(_trail, nextLead))
                {
                    return true;
                }

                if (TrySplitTrail(_trail, out var firstTrail, out var secondLead) &&
                    firstTrail == expectedTrail &&
                    secondLead == nextLead)
                {
                    return true;
                }
            }

            return false;
        }

        public void Reset()
        {
            _lead = -1;
            _vowel = -1;
            _trail = 0;
        }

        public static bool IsHangul(char value)
        {
            return (value >= '\uac00' && value <= '\ud7a3') ||
                   (value >= '\u3131' && value <= '\u3163');
        }

        private string TypeConsonant(int lead)
        {
            if (_lead < 0 && _vowel < 0)
            {
                _lead = lead;
                return string.Empty;
            }

            if (_lead < 0 && _vowel >= 0)
            {
                var committed = CompositionText;
                _lead = lead;
                _vowel = -1;
                return committed;
            }

            if (_vowel < 0)
            {
                var committed = CompositionText;
                _lead = lead;
                return committed;
            }

            if (_trail == 0)
            {
                if (TryLeadToTrail(lead, out var trail))
                {
                    _trail = trail;
                    return string.Empty;
                }

                var committed = FlushComposition();
                _lead = lead;
                return committed;
            }

            if (TryCombineTrail(_trail, lead, out var combinedTrail))
            {
                _trail = combinedTrail;
                return string.Empty;
            }

            var completed = FlushComposition();
            _lead = lead;
            return completed;
        }

        private string TypeVowel(int vowel)
        {
            if (_lead < 0 && _vowel < 0)
            {
                _vowel = vowel;
                return string.Empty;
            }

            if (_lead < 0)
            {
                if (TryCombineVowel(_vowel, vowel, out var combinedVowel))
                {
                    _vowel = combinedVowel;
                    return string.Empty;
                }

                var committed = CompositionText;
                _vowel = vowel;
                return committed;
            }

            if (_vowel < 0)
            {
                _vowel = vowel;
                return string.Empty;
            }

            if (_trail == 0)
            {
                if (TryCombineVowel(_vowel, vowel, out var combinedVowel))
                {
                    _vowel = combinedVowel;
                    return string.Empty;
                }

                var committed = FlushComposition();
                _vowel = vowel;
                return committed;
            }

            if (TrySplitTrail(_trail, out var firstTrail, out var secondLead))
            {
                _trail = firstTrail;
                var committed = FlushComposition();
                _lead = secondLead;
                _vowel = vowel;
                return committed;
            }

            if (TryTrailToLead(_trail, out var movingLead))
            {
                _trail = 0;
                var committed = FlushComposition();
                _lead = movingLead;
                _vowel = vowel;
                return committed;
            }

            return FlushComposition();
        }

        private string FlushComposition()
        {
            var composition = CompositionText;
            Reset();
            return composition;
        }

        private static char ComposeSyllable(int lead, int vowel, int trail)
        {
            return (char)('\uac00' + ((lead * 21) + vowel) * 28 + trail);
        }

        private static bool TryDecomposeSyllable(char syllable, out int lead, out int vowel, out int trail)
        {
            var offset = syllable - '\uac00';
            if (offset < 0 || offset > '\ud7a3' - '\uac00')
            {
                lead = -1;
                vowel = -1;
                trail = 0;
                return false;
            }

            lead = offset / (21 * 28);
            vowel = (offset % (21 * 28)) / 28;
            trail = offset % 28;
            return true;
        }

        private static bool TryGetLeadIndex(char jamo, out int lead)
        {
            switch (jamo)
            {
                case '\u3131': lead = 0; return true;
                case '\u3132': lead = 1; return true;
                case '\u3134': lead = 2; return true;
                case '\u3137': lead = 3; return true;
                case '\u3138': lead = 4; return true;
                case '\u3139': lead = 5; return true;
                case '\u3141': lead = 6; return true;
                case '\u3142': lead = 7; return true;
                case '\u3143': lead = 8; return true;
                case '\u3145': lead = 9; return true;
                case '\u3146': lead = 10; return true;
                case '\u3147': lead = 11; return true;
                case '\u3148': lead = 12; return true;
                case '\u3149': lead = 13; return true;
                case '\u314a': lead = 14; return true;
                case '\u314b': lead = 15; return true;
                case '\u314c': lead = 16; return true;
                case '\u314d': lead = 17; return true;
                case '\u314e': lead = 18; return true;
                default: lead = -1; return false;
            }
        }

        private static bool TryGetVowelIndex(char jamo, out int vowel)
        {
            switch (jamo)
            {
                case '\u314f': vowel = 0; return true;
                case '\u3150': vowel = 1; return true;
                case '\u3151': vowel = 2; return true;
                case '\u3152': vowel = 3; return true;
                case '\u3153': vowel = 4; return true;
                case '\u3154': vowel = 5; return true;
                case '\u3155': vowel = 6; return true;
                case '\u3156': vowel = 7; return true;
                case '\u3157': vowel = 8; return true;
                case '\u315b': vowel = 12; return true;
                case '\u315c': vowel = 13; return true;
                case '\u3160': vowel = 17; return true;
                case '\u3161': vowel = 18; return true;
                case '\u3163': vowel = 20; return true;
                default: vowel = -1; return false;
            }
        }

        private static char LeadToJamo(int lead)
        {
            switch (lead)
            {
                case 0: return '\u3131';
                case 1: return '\u3132';
                case 2: return '\u3134';
                case 3: return '\u3137';
                case 4: return '\u3138';
                case 5: return '\u3139';
                case 6: return '\u3141';
                case 7: return '\u3142';
                case 8: return '\u3143';
                case 9: return '\u3145';
                case 10: return '\u3146';
                case 11: return '\u3147';
                case 12: return '\u3148';
                case 13: return '\u3149';
                case 14: return '\u314a';
                case 15: return '\u314b';
                case 16: return '\u314c';
                case 17: return '\u314d';
                default: return '\u314e';
            }
        }

        private static char VowelToJamo(int vowel)
        {
            switch (vowel)
            {
                case 0: return '\u314f';
                case 1: return '\u3150';
                case 2: return '\u3151';
                case 3: return '\u3152';
                case 4: return '\u3153';
                case 5: return '\u3154';
                case 6: return '\u3155';
                case 7: return '\u3156';
                case 8: return '\u3157';
                case 9: return '\u3158';
                case 10: return '\u3159';
                case 11: return '\u315a';
                case 12: return '\u315b';
                case 13: return '\u315c';
                case 14: return '\u315d';
                case 15: return '\u315e';
                case 16: return '\u315f';
                case 17: return '\u3160';
                case 18: return '\u3161';
                case 19: return '\u3162';
                default: return '\u3163';
            }
        }

        private static bool TryLeadToTrail(int lead, out int trail)
        {
            switch (lead)
            {
                case 0: trail = 1; return true;
                case 1: trail = 2; return true;
                case 2: trail = 4; return true;
                case 3: trail = 7; return true;
                case 5: trail = 8; return true;
                case 6: trail = 16; return true;
                case 7: trail = 17; return true;
                case 9: trail = 19; return true;
                case 10: trail = 20; return true;
                case 11: trail = 21; return true;
                case 12: trail = 22; return true;
                case 14: trail = 23; return true;
                case 15: trail = 24; return true;
                case 16: trail = 25; return true;
                case 17: trail = 26; return true;
                case 18: trail = 27; return true;
                default: trail = 0; return false;
            }
        }

        private static bool TryTrailToLead(int trail, out int lead)
        {
            switch (trail)
            {
                case 1: lead = 0; return true;
                case 2: lead = 1; return true;
                case 4: lead = 2; return true;
                case 7: lead = 3; return true;
                case 8: lead = 5; return true;
                case 16: lead = 6; return true;
                case 17: lead = 7; return true;
                case 19: lead = 9; return true;
                case 20: lead = 10; return true;
                case 21: lead = 11; return true;
                case 22: lead = 12; return true;
                case 23: lead = 14; return true;
                case 24: lead = 15; return true;
                case 25: lead = 16; return true;
                case 26: lead = 17; return true;
                case 27: lead = 18; return true;
                default: lead = -1; return false;
            }
        }

        private static bool TryCombineVowel(int first, int second, out int combined)
        {
            if (first == 8 && second == 0) { combined = 9; return true; }
            if (first == 8 && second == 1) { combined = 10; return true; }
            if (first == 8 && second == 20) { combined = 11; return true; }
            if (first == 13 && second == 4) { combined = 14; return true; }
            if (first == 13 && second == 5) { combined = 15; return true; }
            if (first == 13 && second == 20) { combined = 16; return true; }
            if (first == 18 && second == 20) { combined = 19; return true; }

            combined = -1;
            return false;
        }

        private static bool TrySplitVowel(int vowel, out int first)
        {
            switch (vowel)
            {
                case 9:
                case 10:
                case 11:
                    first = 8;
                    return true;
                case 14:
                case 15:
                case 16:
                    first = 13;
                    return true;
                case 19:
                    first = 18;
                    return true;
                default:
                    first = -1;
                    return false;
            }
        }

        private static bool TryCombineTrail(int firstTrail, int secondLead, out int combinedTrail)
        {
            if (firstTrail == 1 && secondLead == 9) { combinedTrail = 3; return true; }
            if (firstTrail == 4 && secondLead == 12) { combinedTrail = 5; return true; }
            if (firstTrail == 4 && secondLead == 18) { combinedTrail = 6; return true; }
            if (firstTrail == 8 && secondLead == 0) { combinedTrail = 9; return true; }
            if (firstTrail == 8 && secondLead == 6) { combinedTrail = 10; return true; }
            if (firstTrail == 8 && secondLead == 7) { combinedTrail = 11; return true; }
            if (firstTrail == 8 && secondLead == 9) { combinedTrail = 12; return true; }
            if (firstTrail == 8 && secondLead == 16) { combinedTrail = 13; return true; }
            if (firstTrail == 8 && secondLead == 17) { combinedTrail = 14; return true; }
            if (firstTrail == 8 && secondLead == 18) { combinedTrail = 15; return true; }
            if (firstTrail == 17 && secondLead == 9) { combinedTrail = 18; return true; }

            combinedTrail = 0;
            return false;
        }

        private static bool TrySplitTrail(int trail, out int firstTrail, out int secondLead)
        {
            switch (trail)
            {
                case 3: firstTrail = 1; secondLead = 9; return true;
                case 5: firstTrail = 4; secondLead = 12; return true;
                case 6: firstTrail = 4; secondLead = 18; return true;
                case 9: firstTrail = 8; secondLead = 0; return true;
                case 10: firstTrail = 8; secondLead = 6; return true;
                case 11: firstTrail = 8; secondLead = 7; return true;
                case 12: firstTrail = 8; secondLead = 9; return true;
                case 13: firstTrail = 8; secondLead = 16; return true;
                case 14: firstTrail = 8; secondLead = 17; return true;
                case 15: firstTrail = 8; secondLead = 18; return true;
                case 18: firstTrail = 17; secondLead = 9; return true;
                default:
                    firstTrail = 0;
                    secondLead = -1;
                    return false;
            }
        }

        private static bool VowelCanBecome(int current, int expected)
        {
            if (current == expected)
            {
                return true;
            }

            return (current == 8 && (expected == 9 || expected == 10 || expected == 11)) ||
                   (current == 13 && (expected == 14 || expected == 15 || expected == 16)) ||
                   (current == 18 && expected == 19);
        }

        private static bool TrailCanBecome(int current, int expected)
        {
            if (current == expected)
            {
                return true;
            }

            if (expected == 0)
            {
                return false;
            }

            return TrySplitTrail(expected, out var firstTrail, out _) && firstTrail == current;
        }

        private static bool TrailCanMoveToLead(int trail, int expectedLead)
        {
            return TryTrailToLead(trail, out var lead) && lead == expectedLead;
        }
    }
}
