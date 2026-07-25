using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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
        private static readonly Color EnemyBlankColor = new Color(0.63f, 0.9f, 1f, 1f);
        private static readonly Color RoundBlankColor = new Color(1f, 0.88f, 0.42f, 1f);
        private static readonly Color DifferenceBlankColor = new Color(0.72f, 0.94f, 0.5f, 1f);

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
            WordSentenceClickUi.Stretch(_root, 0f, 0f, 0f, 0f);

            var background = WordSentenceClickUi.AddPanel("Background", _root, WordSentenceClickUi.Ink);
            WordSentenceClickUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var header = WordSentenceClickUi.AddPanel("Header", _root, WordSentenceClickUi.Panel);
            WordSentenceClickUi.StretchHorizontalFromTop(header.rectTransform, 24f, 24f, 24f, 220f);

            _titleText = WordSentenceClickUi.AddText(
                "Title",
                header.transform,
                _round.title,
                30,
                TextAnchor.UpperLeft,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(_titleText.rectTransform, 18f, 230f, 12f, 74f);

            _timerText = WordSentenceClickUi.AddText(
                "Timer",
                header.transform,
                "60",
                28,
                TextAnchor.UpperRight,
                WordSentenceClickUi.Gold,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(_timerText.rectTransform, 18f, 18f, 12f, 80f);

            var timerFrame = WordSentenceClickUi.AddPanel("Timer Gauge", header.transform, new Color(1f, 0.89f, 0.93f, 1f));
            timerFrame.rectTransform.anchorMin = new Vector2(1f, 1f);
            timerFrame.rectTransform.anchorMax = new Vector2(1f, 1f);
            timerFrame.rectTransform.pivot = new Vector2(1f, 1f);
            timerFrame.rectTransform.anchoredPosition = new Vector2(-18f, -54f);
            timerFrame.rectTransform.sizeDelta = new Vector2(210f, 12f);

            _timerFill = WordSentenceClickUi.AddPanel("Timer Gauge Fill", timerFrame.transform, WordSentenceClickUi.Gold);
            _timerFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _timerFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _timerFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _timerFill.rectTransform.offsetMin = Vector2.zero;
            _timerFill.rectTransform.offsetMax = Vector2.zero;

            CreateSentenceBoard(header.rectTransform);

            _hintText = WordSentenceClickUi.AddText(
                "Hint",
                _root,
                _round.instruction,
                20,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper);
            WordSentenceClickUi.StretchHorizontalFromTop(_hintText.rectTransform, 38f, 170f, 252f, 40f);

            _progressText = WordSentenceClickUi.AddText(
                "Progress",
                _root,
                string.Empty,
                20,
                TextAnchor.MiddleRight,
                WordSentenceClickUi.Gold,
                FontStyle.Bold);
            WordSentenceClickUi.StretchHorizontalFromTop(_progressText.rectTransform, 38f, 38f, 252f, 40f);

            var playAreaImage = WordSentenceClickUi.AddPanel("Word Play Area", _root, new Color(1f, 0.89f, 0.93f, 0.88f));
            _playArea = playAreaImage.rectTransform;
            WordSentenceClickUi.Stretch(_playArea, 34f, 34f, 304f, 92f);
            _playArea.gameObject.AddComponent<RectMask2D>();
            CreateSpotlight();

            _feedbackText = WordSentenceClickUi.AddText(
                "Footer",
                _root,
                "목숨은 3개입니다. 엉뚱한 단어를 누르면 바로 목숨이 줄어듭니다.",
                17,
                TextAnchor.MiddleCenter,
                new Color(0.56f, 0.5f, 0.54f, 1f));
            WordSentenceClickUi.StretchHorizontalFromBottom(_feedbackText.rectTransform, 34f, 34f, 24f, 42f);

            var resultImage = WordSentenceClickUi.AddRoundedPanel("Result Panel", _root, Color.white);
            _resultPanel = resultImage.gameObject;
            WordSentenceClickUi.Center(resultImage.rectTransform, new Vector2(620f, 220f), Vector2.zero);
            var resultOutline = resultImage.gameObject.AddComponent<Outline>();
            resultOutline.effectColor = new Color(0.9f, 0.2f, 0.43f, 0.5f);
            resultOutline.effectDistance = new Vector2(3f, -3f);
            _resultPanel.SetActive(false);

            _resultText = WordSentenceClickUi.AddText(
                "Result Text",
                resultImage.transform,
                string.Empty,
                28,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(_resultText.rectTransform, 28f, 28f, 28f, 28f);
        }

        private void CreateSentenceBoard(RectTransform header)
        {
            _sentenceBlanks.Clear();

            var board = WordSentenceClickUi.AddRect("Answer Sentence", header);
            WordSentenceClickUi.Stretch(board, 18f, 18f, 62f, 10f);

            CreateSentenceRow(
                board,
                0f,
                SentencePart.Text("단순히 ", 72f),
                SentencePart.Blank(0, 74f, EnemyBlankColor),
                SentencePart.Text("을 막는 게임보다는,", 210f));

            CreateSentenceRow(
                board,
                44f,
                SentencePart.Text("이전 ", 58f),
                SentencePart.Blank(1, 104f, RoundBlankColor),
                SentencePart.Text("의 플레이가 다음 ", 184f),
                SentencePart.Blank(1, 104f, RoundBlankColor),
                SentencePart.Text("에 영향을 주는 구조를 넣으면", 292f));

            CreateSentenceRow(
                board,
                88f,
                SentencePart.Blank(2, 116f, DifferenceBlankColor),
                SentencePart.Text("이 생길 것 같습니다.", 210f));
        }

        private void CreateSentenceRow(RectTransform parent, float top, params SentencePart[] parts)
        {
            var row = WordSentenceClickUi.AddRect("Sentence Row", parent);
            WordSentenceClickUi.StretchHorizontalFromTop(row, 0f, 0f, top, 40f);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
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
            var text = WordSentenceClickUi.AddText(
                "Sentence Text",
                parent,
                value,
                23,
                TextAnchor.MiddleLeft,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(width, 40f);
            var layoutElement = text.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = width;
        }

        private void AddSentenceBlank(Transform parent, int stepIndex, float width, Color color)
        {
            var panel = WordSentenceClickUi.AddRoundedPanel("Sentence Blank", parent, color);
            panel.raycastTarget = false;
            panel.rectTransform.sizeDelta = new Vector2(width, 38f);
            var layoutElement = panel.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = width;

            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.22f, 0.2f, 0.22f, 0.24f);
            outline.effectDistance = new Vector2(1f, -1f);

            var label = WordSentenceClickUi.AddText(
                "Blank Value",
                panel.transform,
                "_____",
                22,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            label.raycastTarget = false;
            WordSentenceClickUi.Stretch(label.rectTransform, 8f, 8f, 3f, 3f);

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
            var label = WordSentenceClickUi.AddText(
                "Word - " + word,
                _playArea,
                word,
                fontSize,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            label.raycastTarget = false;

            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(3f, -3f);

            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(2f, 2f);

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
                    ? new Color(0.79f, 0.09f, 0.33f, 1f)
                    : WordSentenceClickUi.Paper;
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

            var burst = WordSentenceClickUi.AddText(
                "Pick Burst",
                _playArea,
                "+" + word,
                27,
                TextAnchor.MiddleCenter,
                new Color(0.79f, 0.09f, 0.33f, 1f),
                FontStyle.Bold);
            burst.raycastTarget = false;
            WordSentenceClickUi.Center(burst.rectTransform, new Vector2(320f, 56f), position);
            var outline = burst.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(2f, -2f);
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
                burst.color = new Color(0.79f, 0.09f, 0.33f, alpha);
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
                    ? new Color(1f, 0.25f, 0.28f, 1f)
                    : WordSentenceClickUi.Gold;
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
