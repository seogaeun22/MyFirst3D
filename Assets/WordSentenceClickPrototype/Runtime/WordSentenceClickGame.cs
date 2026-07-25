using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PresentationUi = MyFirst3D.CardPresentation.CardPresentationMiniGameUi;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Word Sentence Click Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class WordSentenceClickGame : MonoBehaviour
    {
        private const float PickBurstSeconds = 0.45f;
        private const int MaxLives = 3;
        private const string CompletedSentence =
            "단순히 적을 막는 게임보다는, 이전 라운드의 플레이가 다음 라운드에 영향을 주는 구조를 넣으면 차별점이 생길 것 같습니다.";
        private static readonly Color EnemyBlankColor = PresentationUi.SoftPink;
        private static readonly Color RoundBlankColor = PresentationUi.MainPink;
        private static readonly Color DifferenceBlankColor = PresentationUi.Disabled;

        [SerializeField] private int roundIndex;

        private readonly List<WordToken> _tokens = new List<WordToken>();
        private readonly List<string> _selectedWords = new List<string>();
        private readonly List<string> _answers = new List<string>();
        private readonly List<SentenceBlank> _sentenceBlanks = new List<SentenceBlank>();

        private WordSentenceClickRound _round;
        private RectTransform _root;
        private RectTransform _playArea;
        private WordSentenceClickSpotlight _spotlight;
        private Text _titleText;
        private Text _timerText;
        private Text _hintText;
        private Text _progressText;
        private Text _feedbackText;
        private Text _resultText;
        private Image _timerFill;
        private Image _playAreaBorder;
        private GameObject _resultPanel;
        private Canvas _canvas;
        private Camera _eventCamera;
        private float _remainingTime;
        private float _timeLimit;
        private float _feedbackPulseRemaining;
        private int _slotCount;
        private int _remainingLives;
        private bool _running;
        private bool _finished;
        private Coroutine _completionRoutine;
        private MiniGameSoundEffects _soundEffects;

        public event Action<string> Completed;

        public void Configure(WordSentenceClickRound round)
        {
            _round = round;
        }

        public void Begin()
        {
            _round ??= WordSentenceClickConfigLoader.Load().GetRound(roundIndex);
            _root = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            _eventCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;

            ClearChildren();
            BuildUi();
            ResetRoundState();
            Canvas.ForceUpdateCanvases();
            RespawnWords();
            UpdateHud();

            _soundEffects = MiniGameSoundEffects.CreateCute(gameObject);
            _soundEffects.PlayStart();

            _running = true;
            _finished = false;
        }

        private void Update()
        {
            if (!_running || _finished)
            {
                return;
            }

            _remainingTime -= Time.deltaTime;
            MoveTokens(Time.deltaTime);
            UpdateTokenVisuals();
            UpdateSpotlight();

            if (WordSentenceClickUi.TryGetPrimaryClick(out var clickPosition))
            {
                HandleClick(clickPosition);
            }

            if (_remainingTime <= 0f)
            {
                Finish(false, "시간이 끝났습니다.", true);
            }

            UpdateHud();
        }

        private void BuildUi()
        {
            PresentationUi.Stretch(_root, 0f, 0f, 0f, 0f);

            var background = PresentationUi.AddTitleBackground("Background", _root);
            PresentationUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var boardColor = new Color(
                PresentationUi.Card.r,
                PresentationUi.Card.g,
                PresentationUi.Card.b,
                0.94f);
            var board = PresentationUi.AddPanel("Word Sentence Board", _root, boardColor, true, true);
            PresentationUi.Anchor(
                board.rectTransform,
                new Vector2(0.035f, 0.05f),
                new Vector2(0.965f, 0.95f),
                Vector2.zero,
                Vector2.zero);
            var boardBorder = PresentationUi.AddRoundedBorder("Board Border", board.transform, PresentationUi.Border);
            PresentationUi.Stretch(boardBorder.rectTransform, 0f, 0f, 0f, 0f);

            var header = PresentationUi.AddPanel("Header", board.transform, Color.clear);
            PresentationUi.StretchHorizontalFromTop(header.rectTransform, 30f, 30f, 14f, 270f);

            _titleText = PresentationUi.AddLogoText(
                "Title",
                header.transform,
                _round.title,
                44,
                TextAnchor.MiddleCenter);
            PresentationUi.Anchor(
                _titleText.rectTransform,
                new Vector2(0.24f, 0.73f),
                new Vector2(0.76f, 0.98f),
                Vector2.zero,
                Vector2.zero);
            _titleText.resizeTextForBestFit = false;

            var timerPill = PresentationUi.AddPanel(
                "Timer Pill",
                header.transform,
                PresentationUi.SoftPink,
                true);
            PresentationUi.Anchor(
                timerPill.rectTransform,
                new Vector2(0.83f, 0.77f),
                new Vector2(0.97f, 0.96f),
                Vector2.zero,
                Vector2.zero);
            var timerBorder = PresentationUi.AddRoundedBorder("Timer Border", timerPill.transform, PresentationUi.Border);
            PresentationUi.Stretch(timerBorder.rectTransform, 0f, 0f, 0f, 0f);

            _timerText = PresentationUi.AddText(
                "Timer",
                timerPill.transform,
                "60",
                31,
                TextAnchor.MiddleCenter,
                PresentationUi.LogoOutline,
                FontStyle.Bold);
            PresentationUi.Stretch(_timerText.rectTransform, 12f, 12f, 3f, 3f);
            _timerText.resizeTextForBestFit = false;

            var timerFrame = PresentationUi.AddPanel("Timer Gauge", header.transform, PresentationUi.SoftPink, true);
            PresentationUi.Anchor(
                timerFrame.rectTransform,
                new Vector2(0.83f, 0.69f),
                new Vector2(0.97f, 0.73f),
                Vector2.zero,
                Vector2.zero);

            _timerFill = PresentationUi.AddPanel("Timer Gauge Fill", timerFrame.transform, PresentationUi.MainPink, true);
            _timerFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _timerFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _timerFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _timerFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            _timerFill.rectTransform.offsetMax = new Vector2(-3f, -3f);

            CreateSentenceBoard(header.rectTransform);

            _hintText = PresentationUi.AddText(
                "Hint",
                board.transform,
                _round.instruction,
                26,
                TextAnchor.MiddleLeft,
                PresentationUi.Ink,
                FontStyle.Bold);
            PresentationUi.StretchHorizontalFromTop(_hintText.rectTransform, 48f, 330f, 294f, 68f);
            _hintText.resizeTextForBestFit = false;

            _progressText = PresentationUi.AddText(
                "Progress",
                board.transform,
                string.Empty,
                22,
                TextAnchor.MiddleRight,
                PresentationUi.DeepPink,
                FontStyle.Bold);
            PresentationUi.StretchHorizontalFromTop(_progressText.rectTransform, 660f, 48f, 294f, 48f);
            _progressText.resizeTextForBestFit = false;

            var playAreaColor = new Color(
                PresentationUi.SoftPink.r,
                PresentationUi.SoftPink.g,
                PresentationUi.SoftPink.b,
                0.72f);
            var playAreaImage = PresentationUi.AddPanel("Word Play Area", board.transform, playAreaColor, true);
            _playArea = playAreaImage.rectTransform;
            PresentationUi.Stretch(_playArea, 42f, 42f, 374f, 88f);
            _playAreaBorder = PresentationUi.AddRoundedBorder("Play Area Border", _playArea, PresentationUi.Border);
            PresentationUi.Stretch(_playAreaBorder.rectTransform, 0f, 0f, 0f, 0f);
            _playArea.gameObject.AddComponent<RectMask2D>();
            CreateSpotlight();

            _feedbackText = PresentationUi.AddText(
                "Footer",
                board.transform,
                "목숨은 3개입니다. 엉뚱한 단어를 누르면 바로 목숨이 줄어듭니다.",
                22,
                TextAnchor.MiddleCenter,
                PresentationUi.Muted);
            PresentationUi.StretchHorizontalFromBottom(_feedbackText.rectTransform, 42f, 42f, 24f, 46f);
            _feedbackText.resizeTextForBestFit = false;

            var resultDimmer = PresentationUi.AddPanel(
                "Result Overlay",
                board.transform,
                new Color(0.22f, 0.10f, 0.16f, 0.18f));
            PresentationUi.Stretch(resultDimmer.rectTransform, 0f, 0f, 0f, 0f);
            resultDimmer.raycastTarget = true;
            _resultPanel = resultDimmer.gameObject;

            var resultImage = PresentationUi.AddPanel(
                "Result Card",
                resultDimmer.transform,
                PresentationUi.Card,
                true,
                true);
            PresentationUi.Center(resultImage.rectTransform, new Vector2(760f, 270f), Vector2.zero);
            var resultBorder = PresentationUi.AddRoundedBorder("Result Border", resultImage.transform, PresentationUi.Border);
            PresentationUi.Stretch(resultBorder.rectTransform, 0f, 0f, 0f, 0f);
            _resultPanel.SetActive(false);

            _resultText = PresentationUi.AddText(
                "Result Text",
                resultImage.transform,
                string.Empty,
                30,
                TextAnchor.MiddleCenter,
                PresentationUi.Ink,
                FontStyle.Bold);
            PresentationUi.Stretch(_resultText.rectTransform, 42f, 42f, 34f, 34f);
        }

        private void CreateSentenceBoard(RectTransform header)
        {
            _sentenceBlanks.Clear();

            var board = PresentationUi.AddRect("Answer Sentence", header);
            PresentationUi.Stretch(board, 28f, 28f, 82f, 8f);

            CreateSentenceRow(
                board,
                0f,
                SentencePart.Text("단순히 ", 86f),
                SentencePart.Blank(0, 92f, EnemyBlankColor),
                SentencePart.Text("을 막는 게임보다는,", 244f));

            CreateSentenceRow(
                board,
                48f,
                SentencePart.Text("이전 ", 68f),
                SentencePart.Blank(1, 124f, RoundBlankColor),
                SentencePart.Text("의 플레이가 다음 ", 218f),
                SentencePart.Blank(1, 124f, RoundBlankColor),
                SentencePart.Text("에 영향을 주는 구조를 넣으면", 344f));

            CreateSentenceRow(
                board,
                96f,
                SentencePart.Blank(2, 140f, DifferenceBlankColor),
                SentencePart.Text("이 생길 것 같습니다.", 248f));
        }

        private void CreateSentenceRow(RectTransform parent, float top, params SentencePart[] parts)
        {
            var row = PresentationUi.AddRect("Sentence Row", parent);
            PresentationUi.StretchHorizontalFromTop(row, 0f, 0f, top, 44f);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 3f;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            foreach (var part in parts)
            {
                if (part.IsBlank)
                {
                    AddSentenceBlank(row, part.StepIndex, part.Width, part.Color);
                }
                else
                {
                    AddSentenceText(row, part.Value, part.Width);
                }
            }
        }

        private static void AddSentenceText(Transform parent, string value, float width)
        {
            var text = PresentationUi.AddText(
                "Sentence Text",
                parent,
                value,
                26,
                TextAnchor.MiddleLeft,
                PresentationUi.Ink,
                FontStyle.Bold);
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            text.rectTransform.sizeDelta = new Vector2(width, 44f);
            var layoutElement = text.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = width;
        }

        private void AddSentenceBlank(Transform parent, int stepIndex, float width, Color color)
        {
            var panel = PresentationUi.AddPanel("Sentence Blank", parent, color, true);
            panel.raycastTarget = false;
            panel.rectTransform.sizeDelta = new Vector2(width, 42f);
            var layoutElement = panel.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = width;

            var border = PresentationUi.AddRoundedBorder("Blank Border", panel.transform, PresentationUi.Border);
            PresentationUi.Stretch(border.rectTransform, 0f, 0f, 0f, 0f);

            var label = PresentationUi.AddText(
                "Blank Value",
                panel.transform,
                "_____",
                26,
                TextAnchor.MiddleCenter,
                PresentationUi.Ink,
                FontStyle.Bold);
            label.raycastTarget = false;
            label.resizeTextForBestFit = false;
            PresentationUi.Stretch(label.rectTransform, 8f, 8f, 3f, 3f);

            _sentenceBlanks.Add(new SentenceBlank
            {
                StepIndex = stepIndex,
                Label = label
            });
        }

        private void CreateSpotlight()
        {
            if (!_round.darknessEnabled)
            {
                return;
            }

            var rect = WordSentenceClickUi.AddRect("Darkness Spotlight", _playArea);
            WordSentenceClickUi.Stretch(rect, 0f, 0f, 0f, 0f);

            _spotlight = rect.gameObject.AddComponent<WordSentenceClickSpotlight>();
            _spotlight.raycastTarget = false;
            _spotlight.Configure(
                _round.darknessAlpha,
                _round.spotlightRadius,
                _round.spotlightSoftness);
            _spotlight.SetReveal(Vector2.zero, false);
        }

        private void ResetRoundState()
        {
            _timeLimit = Mathf.Max(5f, _round.timeLimitSeconds);
            _remainingTime = _timeLimit;
            _feedbackPulseRemaining = 0f;
            _slotCount = Mathf.Max(1, _round.GetSlotCount());
            _remainingLives = MaxLives;
            _selectedWords.Clear();
            _answers.Clear();
            _answers.AddRange(_round.GetAnswers());

            if (_answers.Count == 0)
            {
                _answers.Add("EMPTY ANSWER");
            }
        }

        private void RespawnWords()
        {
            ClearTokens();

            var spawnWords = BuildWordPool();
            Shuffle(spawnWords);

            foreach (var word in spawnWords)
            {
                CreateToken(word);
            }

            if (_spotlight != null)
            {
                _spotlight.transform.SetAsLastSibling();
            }

            if (_playAreaBorder != null)
            {
                _playAreaBorder.transform.SetAsLastSibling();
            }
        }

        private List<string> BuildWordPool()
        {
            var requiredCounts = new Dictionary<string, int>();
            foreach (var answer in _answers)
            {
                var counts = new Dictionary<string, int>();
                foreach (var word in WordSentenceClickRound.SplitWords(answer))
                {
                    counts.TryGetValue(word, out var count);
                    counts[word] = count + 1;
                }

                foreach (var pair in counts)
                {
                    requiredCounts.TryGetValue(pair.Key, out var current);
                    requiredCounts[pair.Key] = Mathf.Max(current, pair.Value);
                }
            }

            var finalCounts = new Dictionary<string, int>(requiredCounts);

            if (_round.fakeWords != null)
            {
                foreach (var fakeWord in _round.fakeWords)
                {
                    var normalized = WordSentenceClickRound.NormalizeSentence(fakeWord);
                    if (string.IsNullOrWhiteSpace(normalized))
                    {
                        continue;
                    }

                    finalCounts.TryGetValue(normalized, out var count);
                    finalCounts[normalized] = count + 1;
                }
            }

            ApplyWordCountOverrides(finalCounts, requiredCounts);

            var words = new List<string>();
            foreach (var pair in finalCounts)
            {
                for (var i = 0; i < pair.Value; i++)
                {
                    words.Add(pair.Key);
                }
            }

            return words;
        }

        private void ApplyWordCountOverrides(
            Dictionary<string, int> finalCounts,
            IReadOnlyDictionary<string, int> requiredCounts)
        {
            if (_round.wordCounts == null)
            {
                return;
            }

            foreach (var wordCount in _round.wordCounts)
            {
                if (wordCount == null)
                {
                    continue;
                }

                var normalized = WordSentenceClickRound.NormalizeSentence(wordCount.word);
                if (string.IsNullOrWhiteSpace(normalized))
                {
                    continue;
                }

                requiredCounts.TryGetValue(normalized, out var requiredCount);
                var configuredCount = Mathf.Max(0, wordCount.count);
                var finalCount = Mathf.Max(requiredCount, configuredCount);

                if (finalCount <= 0)
                {
                    finalCounts.Remove(normalized);
                }
                else
                {
                    finalCounts[normalized] = finalCount;
                }
            }
        }

        private void UpdateSpotlight()
        {
            if (_spotlight == null)
            {
                return;
            }

            if (!WordSentenceClickUi.TryGetPrimaryPointer(out var screenPosition) ||
                !RectTransformUtility.RectangleContainsScreenPoint(_playArea, screenPosition, _eventCamera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _playArea,
                    screenPosition,
                    _eventCamera,
                    out var localPosition))
            {
                _spotlight.SetReveal(Vector2.zero, false);
                return;
            }

            _spotlight.SetReveal(localPosition, true);
        }

        private void CreateToken(string word)
        {
            var fontSize = Mathf.Max(24, _round.wordFontSize);
            var label = PresentationUi.AddText(
                "Word - " + word,
                _playArea,
                word,
                fontSize,
                TextAnchor.MiddleCenter,
                PresentationUi.Ink,
                FontStyle.Bold);
            label.raycastTarget = false;

            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(
                Mathf.Clamp(86f + word.Length * fontSize * 0.86f, 160f, 420f),
                Mathf.Clamp(fontSize + 40f, 76f, 120f));

            var bounds = _playArea.rect;
            var halfSize = rect.sizeDelta * 0.5f;
            rect.anchoredPosition = new Vector2(
                UnityEngine.Random.Range(bounds.xMin + halfSize.x, bounds.xMax - halfSize.x),
                UnityEngine.Random.Range(bounds.yMin + halfSize.y, bounds.yMax - halfSize.y));

            var direction = UnityEngine.Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.1f)
            {
                direction = Vector2.right;
            }

            _tokens.Add(new WordToken
            {
                Word = word,
                Text = label,
                Rect = rect,
                Velocity = direction * UnityEngine.Random.Range(80f, 155f),
                Phase = UnityEngine.Random.Range(0f, 20f)
            });
        }

        private void MoveTokens(float deltaTime)
        {
            var bounds = _playArea.rect;
            var pressure = 1f - Mathf.Clamp01(_remainingTime / Mathf.Max(0.01f, _timeLimit));
            var speedMultiplier = Mathf.Lerp(1f, 1.42f, pressure);
            foreach (var token in _tokens)
            {
                if (token.Rect == null)
                {
                    continue;
                }

                var position = token.Rect.anchoredPosition + token.Velocity * (deltaTime * speedMultiplier);
                var halfSize = token.Rect.sizeDelta * 0.5f;

                if (position.x - halfSize.x < bounds.xMin || position.x + halfSize.x > bounds.xMax)
                {
                    token.Velocity.x *= -1f;
                    position.x = Mathf.Clamp(position.x, bounds.xMin + halfSize.x, bounds.xMax - halfSize.x);
                }

                if (position.y - halfSize.y < bounds.yMin || position.y + halfSize.y > bounds.yMax)
                {
                    token.Velocity.y *= -1f;
                    position.y = Mathf.Clamp(position.y, bounds.yMin + halfSize.y, bounds.yMax - halfSize.y);
                }

                token.Rect.anchoredPosition = position;
            }
        }

        private void UpdateTokenVisuals()
        {
            WordSentenceClickUi.TryGetPrimaryPointer(out var pointerPosition);

            for (var i = 0; i < _tokens.Count; i++)
            {
                var token = _tokens[i];
                if (token.Rect == null || token.Text == null)
                {
                    continue;
                }

                var hovered = pointerPosition != Vector2.zero && IsClicked(token.Rect, pointerPosition);
                var pulse = Mathf.Sin(Time.time * 4.8f + token.Phase) * 0.035f;
                var scale = (hovered ? 1.18f : 1f) + pulse;
                token.Rect.localScale = new Vector3(scale, scale, 1f);
                token.Text.color = hovered
                    ? PresentationUi.Accent
                    : PresentationUi.Ink;
            }
        }

        private void HandleClick(Vector2 screenPosition)
        {
            for (var i = _tokens.Count - 1; i >= 0; i--)
            {
                var token = _tokens[i];
                if (token.Rect == null || !IsClicked(token.Rect, screenPosition))
                {
                    continue;
                }

                SelectToken(token);
                return;
            }
        }

        private bool IsClicked(RectTransform rect, Vector2 screenPosition)
        {
            return rect != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, _eventCamera);
        }

        private void SelectToken(WordToken token)
        {
            if (_selectedWords.Count >= _slotCount)
            {
                ApplyWrongPick(token, "이미 문장이 가득 찼습니다.");
                return;
            }

            if (!IsValidNextWord(token.Word))
            {
                ApplyWrongPick(token, "틀린 단어입니다.");
                return;
            }

            _selectedWords.Add(token.Word);
            _soundEffects?.PlayAction();
            SpawnPickBurst(token.Rect.anchoredPosition, token.Word);
            _tokens.Remove(token);
            Destroy(token.Rect.gameObject);
            _feedbackPulseRemaining = 0.28f;
            _feedbackText.text = "현재 칸에 들어갔습니다: " + token.Word;
            UpdateHud();

            if (_selectedWords.Count >= _slotCount)
            {
                ResolveSelection();
            }
        }

        private void ApplyWrongPick(WordToken token, string message)
        {
            _soundEffects?.PlayMistake();
            _remainingLives = Mathf.Max(0, _remainingLives - 1);
            SpawnPickBurst(token.Rect.anchoredPosition, "목숨 -1");
            _feedbackPulseRemaining = 0.28f;
            _feedbackText.text = $"{message} 목숨 {_remainingLives}/{MaxLives}";
            UpdateHud();

            if (_remainingLives <= 0)
            {
                Finish(false, "목숨을 모두 잃었습니다.", false, true);
            }
        }

        private bool IsValidNextWord(string word)
        {
            var words = new List<string>(_selectedWords) { word };
            var sentence = WordSentenceClickRound.NormalizeSentence(string.Join(" ", words));
            for (var i = 0; i < _answers.Count; i++)
            {
                // Once a prefix is chosen, words from another answer path must count as wrong.
                if (_answers[i] == sentence || _answers[i].StartsWith(sentence + " ", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolveSelection()
        {
            var sentence = WordSentenceClickRound.NormalizeSentence(string.Join(" ", _selectedWords));
            var success = _answers.Contains(sentence);
            Finish(success, success ? CompletedSentence : sentence);
        }

        private void Finish(bool success, string detail, bool timedOut = false, bool failureSoundAlreadyPlayed = false)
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
            else if (!failureSoundAlreadyPlayed)
            {
                _soundEffects?.PlayMistake();
            }

            _resultPanel.SetActive(true);
            _resultText.color = success ? PresentationUi.Success : PresentationUi.Failure;
            _resultText.text = success
                ? $"성공\n{detail}"
                : $"실패\n{detail}";

            var resultKey = success ? _round.successResultKey : _round.failureResultKey;
            _completionRoutine = StartCoroutine(CompleteAfterDelay(resultKey));
        }

        private void SpawnPickBurst(Vector2 position, string word)
        {
            if (_playArea == null)
            {
                return;
            }

            var burst = PresentationUi.AddText(
                "Pick Burst",
                _playArea,
                "+" + word,
                27,
                TextAnchor.MiddleCenter,
                PresentationUi.Accent,
                FontStyle.Bold);
            burst.raycastTarget = false;
            PresentationUi.Center(burst.rectTransform, new Vector2(320f, 56f), position);
            StartCoroutine(AnimatePickBurst(burst));
        }

        private static IEnumerator AnimatePickBurst(Text burst)
        {
            if (burst == null)
            {
                yield break;
            }

            var rect = burst.rectTransform;
            var startPosition = rect.anchoredPosition;
            var elapsed = 0f;
            while (elapsed < PickBurstSeconds && burst != null)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / PickBurstSeconds);
                var alpha = 1f - t;
                rect.anchoredPosition = startPosition + new Vector2(0f, 34f * t);
                rect.localScale = Vector3.one * Mathf.Lerp(1.05f, 0.84f, t);
                burst.color = new Color(
                    PresentationUi.Accent.r,
                    PresentationUi.Accent.g,
                    PresentationUi.Accent.b,
                    alpha);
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

        private void UpdateHud()
        {
            if (_timerText != null)
            {
                _timerText.text = Mathf.CeilToInt(Mathf.Max(0f, _remainingTime)).ToString();
            }

            if (_timerFill != null)
            {
                var normalizedTime = Mathf.Clamp01(_remainingTime / Mathf.Max(0.01f, _timeLimit));
                _timerFill.rectTransform.anchorMax = new Vector2(normalizedTime, 1f);
                _timerFill.color = normalizedTime < 0.28f
                    ? PresentationUi.Failure
                    : PresentationUi.MainPink;
            }

            UpdateSentenceBlanks();

            if (_progressText != null)
            {
                _progressText.text = $"목숨 {_remainingLives}/{MaxLives}   칸 {_selectedWords.Count}/{_slotCount}";
            }

            if (_feedbackText != null && _feedbackPulseRemaining > 0f)
            {
                _feedbackPulseRemaining -= Time.deltaTime;
                var pulse = 1f + Mathf.Clamp01(_feedbackPulseRemaining / 0.28f) * 0.08f;
                _feedbackText.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_feedbackText != null)
            {
                _feedbackText.rectTransform.localScale = Vector3.one;
            }
        }

        private void UpdateSentenceBlanks()
        {
            foreach (var blank in _sentenceBlanks)
            {
                if (blank.Label != null)
                {
                    blank.Label.text = blank.StepIndex < _selectedWords.Count
                        ? _selectedWords[blank.StepIndex]
                        : "_____";
                }
            }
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

            _tokens.Clear();
        }

        private void ClearTokens()
        {
            foreach (var token in _tokens)
            {
                if (token.Rect != null)
                {
                    Destroy(token.Rect.gameObject);
                }
            }

            _tokens.Clear();
            _selectedWords.Clear();
        }

        private static void Shuffle<T>(IList<T> values)
        {
            for (var i = values.Count - 1; i > 0; i--)
            {
                var other = UnityEngine.Random.Range(0, i + 1);
                (values[i], values[other]) = (values[other], values[i]);
            }
        }

        private sealed class WordToken
        {
            public string Word;
            public Text Text;
            public RectTransform Rect;
            public Vector2 Velocity;
            public float Phase;
        }

        private sealed class SentenceBlank
        {
            public int StepIndex;
            public Text Label;
        }

        private readonly struct SentencePart
        {
            public readonly bool IsBlank;
            public readonly string Value;
            public readonly int StepIndex;
            public readonly float Width;
            public readonly Color Color;

            private SentencePart(bool isBlank, string value, int stepIndex, float width, Color color)
            {
                IsBlank = isBlank;
                Value = value;
                StepIndex = stepIndex;
                Width = width;
                Color = color;
            }

            public static SentencePart Text(string value, float width)
            {
                return new SentencePart(false, value, -1, width, Color.clear);
            }

            public static SentencePart Blank(int stepIndex, float width, Color color)
            {
                return new SentencePart(true, string.Empty, stepIndex, width, color);
            }
        }
    }
}
