using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using SharedMiniGameUi = MyFirst3D.CardPresentation.CardPresentationMiniGameUi;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Love Shout Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class LoveShoutGame : MonoBehaviour
    {
        private const float RecordSeconds = 3f;
        private const int SampleRate = 44100;
        private const int ClipSeconds = 4;
        private const int SampleWindow = 1024;
        private const float MinimumDbfs = -60f;
        private const float TargetDb = 75f;
        private const float GoodDb = 82f;
        private const float ExplosionDb = 92f;
        private readonly float[] _sampleBuffer = new float[SampleWindow];

        private RectTransform _root;
        private RectTransform _auraRect;
        private RectTransform _meterFrame;
        private RectTransform _meterFill;
        private RectTransform _peakMarker;
        private Image _auraImage;
        private Image _meterFillImage;
        private Text _statusText;
        private Text _countdownText;
        private Text _rankText;
        private Text _currentDbText;
        private Text _maxDbText;
        private Text _resultText;
        private GameObject _resultPanel;
        private AudioClip _microphoneClip;
        private Coroutine _completionRoutine;
        private float _remainingTime;
        private float _currentGameDb;
        private float _maxGameDb;
        private bool _running;
        private bool _recording;
        private bool _finished;
        private MiniGameSoundEffects _soundEffects;

        public event Action<string> Completed;

        public void Begin()
        {
            _root = GetComponent<RectTransform>();
            ClearChildren();
            BuildUi();
            ResetRound();
            _soundEffects = MiniGameSoundEffects.CreateCute(gameObject);
            _soundEffects.PlayStart();
            _running = true;
            StartCoroutine(StartMicrophoneRoutine());
        }

        private void OnDisable()
        {
            StopMicrophone();
        }

        private void OnDestroy()
        {
            StopMicrophone();
        }

        private void Update()
        {
            if (!_running || _finished || !_recording)
            {
                return;
            }

            _remainingTime -= Time.deltaTime;
            SampleMicrophone();
            UpdateHud();

            if (_remainingTime <= 0f)
            {
                FinishRound();
            }
        }

        private IEnumerator StartMicrophoneRoutine()
        {
            _statusText.text = "Windows \uae30\ubcf8 \ub9c8\uc774\ud06c \uc900\ube44 \uc911...";

            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            }

            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                FailWithoutMicrophone("\ub9c8\uc774\ud06c \uad8c\ud55c\uc774 \uc5c6\uc5b4.");
                yield break;
            }

            if (Microphone.devices.Length == 0)
            {
                FailWithoutMicrophone("\uc0ac\uc6a9\ud560 \ub9c8\uc774\ud06c\ub97c \ucc3e\uc9c0 \ubabb\ud588\uc5b4.");
                yield break;
            }

            _microphoneClip = Microphone.Start(null, false, ClipSeconds, SampleRate);
            if (_microphoneClip == null)
            {
                FailWithoutMicrophone("\ub9c8\uc774\ud06c\ub97c \uc2dc\uc791\ud558\uc9c0 \ubabb\ud588\uc5b4.");
                yield break;
            }

            var waitUntil = Time.realtimeSinceStartup + 1.2f;
            while (Microphone.GetPosition(null) <= 0 && Time.realtimeSinceStartup < waitUntil)
            {
                yield return null;
            }

            if (Microphone.GetPosition(null) <= 0)
            {
                FailWithoutMicrophone("\ub9c8\uc774\ud06c \uc785\ub825\uc774 \uc5c6\uc5b4.");
                yield break;
            }

            _recording = true;
            _statusText.text = "\ud06c\uac8c \uc678\uce58\uc138\uc694!";
            UpdateHud();
        }

        private void ResetRound()
        {
            _remainingTime = RecordSeconds;
            _currentGameDb = 0f;
            _maxGameDb = 0f;
            _recording = false;
            _finished = false;
            SetMeter(0f);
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
            var board = SharedMiniGameUi.AddPanel("Love Shout Board", _root, boardColor, true);
            SharedMiniGameUi.Anchor(
                board.rectTransform,
                new Vector2(0.075f, 0.06f),
                new Vector2(0.925f, 0.94f),
                Vector2.zero,
                Vector2.zero);

            var boardBorder = SharedMiniGameUi.AddRoundedBorder(
                "Love Shout Board Border",
                board.transform,
                SharedMiniGameUi.Border);
            SharedMiniGameUi.Stretch(boardBorder.rectTransform, 0f, 0f, 0f, 0f);

            var auraColor = new Color(
                SharedMiniGameUi.SoftPink.r,
                SharedMiniGameUi.SoftPink.g,
                SharedMiniGameUi.SoftPink.b,
                0.2f);
            var auraImage = SharedMiniGameUi.AddCircle("Voice Aura", board.transform, auraColor);
            _auraImage = auraImage;
            _auraRect = auraImage.rectTransform;
            SharedMiniGameUi.Anchor(
                _auraRect,
                new Vector2(0.33f, 0.22f),
                new Vector2(0.67f, 0.74f),
                Vector2.zero,
                Vector2.zero);

            var header = SharedMiniGameUi.AddPanel("Header", board.transform, Color.clear);
            SharedMiniGameUi.Anchor(
                header.rectTransform,
                new Vector2(0f, 0.86f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero);

            var title = SharedMiniGameUi.AddLogoText(
                "Game Title",
                header.transform,
                "\uc0ac\ub791\ud574!!",
                96,
                TextAnchor.MiddleCenter);
            SharedMiniGameUi.Anchor(
                title.rectTransform,
                new Vector2(0.2f, -0.1f),
                new Vector2(0.8f, 1.1f),
                Vector2.zero,
                Vector2.zero);
            title.color = SharedMiniGameUi.MainPink;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.resizeTextForBestFit = false;

            var timerPill = SharedMiniGameUi.AddPanel(
                "Timer Pill",
                header.transform,
                SharedMiniGameUi.SoftPink,
                true);
            SharedMiniGameUi.Anchor(
                timerPill.rectTransform,
                new Vector2(0.82f, 0.2f),
                new Vector2(0.965f, 0.84f),
                Vector2.zero,
                Vector2.zero);

            _countdownText = SharedMiniGameUi.AddText(
                "Countdown",
                timerPill.transform,
                "3.0",
                31,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.LogoOutline,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_countdownText.rectTransform, 10f, 10f, 4f, 4f);
            _countdownText.resizeTextForBestFit = false;

            var headerLine = SharedMiniGameUi.AddPanel("Header Divider", header.transform, SharedMiniGameUi.Border);
            SharedMiniGameUi.StretchHorizontalFromBottom(headerLine.rectTransform, 0f, 0f, 0f, 1.5f);

            _statusText = SharedMiniGameUi.AddText(
                "Status",
                board.transform,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Ink,
                FontStyle.Bold);
            SharedMiniGameUi.Anchor(
                _statusText.rectTransform,
                new Vector2(0.16f, 0.75f),
                new Vector2(0.84f, 0.84f),
                Vector2.zero,
                Vector2.zero);
            _statusText.resizeTextForBestFit = false;

            _currentDbText = SharedMiniGameUi.AddText(
                "Current Decibel",
                board.transform,
                string.Empty,
                46,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Ink,
                FontStyle.Bold);
            SharedMiniGameUi.Anchor(
                _currentDbText.rectTransform,
                new Vector2(0.23f, 0.54f),
                new Vector2(0.77f, 0.68f),
                Vector2.zero,
                Vector2.zero);
            _currentDbText.resizeTextForBestFit = false;

            _rankText = SharedMiniGameUi.AddText(
                "Shout Rank",
                board.transform,
                "준비",
                34,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Accent,
                FontStyle.Bold);
            SharedMiniGameUi.Anchor(
                _rankText.rectTransform,
                new Vector2(0.26f, 0.46f),
                new Vector2(0.74f, 0.53f),
                Vector2.zero,
                Vector2.zero);
            _rankText.resizeTextForBestFit = false;

            var meterFrame = SharedMiniGameUi.AddPanel(
                "Decibel Meter",
                board.transform,
                SharedMiniGameUi.SoftPink,
                true);
            _meterFrame = meterFrame.rectTransform;
            SharedMiniGameUi.Anchor(
                _meterFrame,
                new Vector2(0.16f, 0.37f),
                new Vector2(0.84f, 0.435f),
                Vector2.zero,
                Vector2.zero);

            var meterBorder = SharedMiniGameUi.AddRoundedBorder(
                "Decibel Meter Border",
                meterFrame.transform,
                SharedMiniGameUi.Border);
            SharedMiniGameUi.Stretch(meterBorder.rectTransform, 0f, 0f, 0f, 0f);

            var meterFillImage = SharedMiniGameUi.AddPanel(
                "Decibel Meter Fill",
                meterFrame.rectTransform,
                SharedMiniGameUi.MainPink,
                true);
            _meterFillImage = meterFillImage;
            _meterFill = meterFillImage.rectTransform;
            _meterFill.anchorMin = new Vector2(0f, 0.5f);
            _meterFill.anchorMax = new Vector2(0f, 0.5f);
            _meterFill.pivot = new Vector2(0f, 0.5f);
            _meterFill.anchoredPosition = new Vector2(8f, 0f);
            _meterFill.sizeDelta = new Vector2(0f, 46f);

            _peakMarker = SharedMiniGameUi.AddPanel(
                "Peak Marker",
                meterFrame.rectTransform,
                SharedMiniGameUi.DeepPink,
                true).rectTransform;
            SharedMiniGameUi.Center(_peakMarker, new Vector2(8f, 74f), Vector2.zero);

            _maxDbText = SharedMiniGameUi.AddText(
                "Max Decibel",
                board.transform,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Accent,
                FontStyle.Bold);
            SharedMiniGameUi.Anchor(
                _maxDbText.rectTransform,
                new Vector2(0.25f, 0.275f),
                new Vector2(0.75f, 0.35f),
                Vector2.zero,
                Vector2.zero);
            _maxDbText.resizeTextForBestFit = false;

            var hint = SharedMiniGameUi.AddText(
                "Hint",
                board.transform,
                "3\ucd08 \ub3d9\uc548 Windows \uae30\ubcf8 \ub9c8\uc774\ud06c\uc5d0 \ub300\uace0 \uc678\uccd0.  \ubaa9\ud45c 75 dB",
                22,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Muted);
            SharedMiniGameUi.Anchor(
                hint.rectTransform,
                new Vector2(0.12f, 0.17f),
                new Vector2(0.88f, 0.245f),
                Vector2.zero,
                Vector2.zero);
            hint.resizeTextForBestFit = false;

            var resultImage = SharedMiniGameUi.AddPanel(
                "Result Panel",
                board.transform,
                SharedMiniGameUi.Card,
                true);
            _resultPanel = resultImage.gameObject;
            SharedMiniGameUi.Anchor(
                resultImage.rectTransform,
                new Vector2(0.25f, 0.28f),
                new Vector2(0.75f, 0.66f),
                Vector2.zero,
                Vector2.zero);

            var resultBorder = SharedMiniGameUi.AddRoundedBorder(
                "Result Border",
                resultImage.transform,
                SharedMiniGameUi.Border);
            SharedMiniGameUi.Stretch(resultBorder.rectTransform, 0f, 0f, 0f, 0f);
            _resultPanel.SetActive(false);

            _resultText = SharedMiniGameUi.AddText(
                "Result Text",
                resultImage.transform,
                string.Empty,
                32,
                TextAnchor.MiddleCenter,
                SharedMiniGameUi.Ink,
                FontStyle.Bold);
            SharedMiniGameUi.Stretch(_resultText.rectTransform, 34f, 34f, 28f, 28f);
        }

        private void SampleMicrophone()
        {
            if (_microphoneClip == null)
            {
                return;
            }

            var position = Microphone.GetPosition(null);
            if (position <= 0)
            {
                return;
            }

            var readCount = Mathf.Min(SampleWindow, position);
            var startPosition = Mathf.Max(0, position - readCount);
            Array.Clear(_sampleBuffer, 0, _sampleBuffer.Length);
            _microphoneClip.GetData(_sampleBuffer, startPosition);

            var sum = 0f;
            for (var i = 0; i < readCount; i++)
            {
                var sample = _sampleBuffer[i];
                sum += sample * sample;
            }

            var rms = Mathf.Sqrt(sum / Mathf.Max(1, readCount));
            var dbfs = rms > 0.00001f ? 20f * Mathf.Log10(rms) : MinimumDbfs;
            _currentGameDb = ConvertToGameDecibels(dbfs);
            if (_currentGameDb > _maxGameDb)
            {
                _maxGameDb = _currentGameDb;
            }
        }

        private static float ConvertToGameDecibels(float dbfs)
        {
            var clamped = Mathf.Clamp(dbfs, MinimumDbfs, 0f);
            return Mathf.Clamp01((clamped - MinimumDbfs) / -MinimumDbfs) * 100f;
        }

        private void UpdateHud()
        {
            if (_countdownText != null)
            {
                _countdownText.text = Mathf.Max(0f, _remainingTime).ToString("0.0");
                var countdownPulse = 1f + Mathf.Clamp01(_currentGameDb / 100f) * 0.08f;
                _countdownText.rectTransform.localScale = new Vector3(countdownPulse, countdownPulse, 1f);
            }

            if (_currentDbText != null)
            {
                _currentDbText.text = "\ud604\uc7ac " + _currentGameDb.ToString("0.0") + " dB";
            }

            if (_maxDbText != null)
            {
                _maxDbText.text = "\ucd5c\uace0 " + _maxGameDb.ToString("0.0") + " dB";
            }

            if (_rankText != null)
            {
                _rankText.text = GetShoutRank(_maxGameDb);
                _rankText.color = GetRankColor(_maxGameDb);
                var rankPulse = 1f + Mathf.Clamp01(_maxGameDb / 100f) * 0.06f;
                _rankText.rectTransform.localScale = new Vector3(rankPulse, rankPulse, 1f);
            }

            SetMeter(_currentGameDb / 100f);
            SetPeakMarker(_maxGameDb / 100f);
            UpdateAura();
        }

        private void SetMeter(float normalized)
        {
            if (_meterFrame == null || _meterFill == null)
            {
                return;
            }

            var clamped = Mathf.Clamp01(normalized);
            var availableWidth = Mathf.Max(0f, _meterFrame.rect.width - 16f);
            _meterFill.sizeDelta = new Vector2(availableWidth * clamped, Mathf.Lerp(46f, 56f, clamped));
            if (_meterFillImage != null)
            {
                _meterFillImage.color = GetRankColor(clamped * 100f);
            }
        }

        private void SetPeakMarker(float normalized)
        {
            if (_meterFrame == null || _peakMarker == null)
            {
                return;
            }

            var clamped = Mathf.Clamp01(normalized);
            var availableWidth = Mathf.Max(0f, _meterFrame.rect.width - 16f);
            var x = Mathf.Lerp(-availableWidth * 0.5f, availableWidth * 0.5f, clamped);
            _peakMarker.anchoredPosition = new Vector2(x, 0f);
            _peakMarker.localScale = Vector3.one * Mathf.Lerp(0.82f, 1.12f, clamped);
        }

        private void UpdateAura()
        {
            if (_auraRect == null || _auraImage == null)
            {
                return;
            }

            var current = Mathf.Clamp01(_currentGameDb / 100f);
            var peak = Mathf.Clamp01(_maxGameDb / 100f);
            var pulse = Mathf.Sin(Time.unscaledTime * Mathf.Lerp(3f, 9f, current)) * 0.025f;
            var scale = Mathf.Lerp(0.9f, 1.22f, current) + pulse;
            _auraRect.localScale = new Vector3(scale, scale, 1f);
            _auraImage.color = new Color(
                SharedMiniGameUi.SoftPink.r,
                SharedMiniGameUi.SoftPink.g,
                SharedMiniGameUi.SoftPink.b,
                Mathf.Lerp(0.1f, 0.34f, Mathf.Max(current, peak * 0.6f)));
        }

        private void FinishRound()
        {
            _recording = false;
            _finished = true;
            StopMicrophone();

            var affection = Mathf.RoundToInt(_maxGameDb);
            var succeeded = _maxGameDb >= TargetDb;
            if (succeeded)
            {
                _soundEffects?.PlaySuccess();
            }
            else
            {
                _soundEffects?.PlayMistake();
            }

            _statusText.text = "\uce21\uc815 \uc644\ub8cc";
            _countdownText.text = "0.0";
            SetMeter(_maxGameDb / 100f);

            var rank = GetShoutRank(_maxGameDb);
            _resultPanel.SetActive(true);
            _resultText.text =
                (succeeded ? rank : "\uc2e4\ud328") + "\n\n" +
                "\ucd5c\uace0 \ub370\uc2dc\ubca8\n" +
                _maxGameDb.ToString("0.0") + " dB\n\n" +
                "\ubc18\uc751 \uae30\ub85d \uc644\ub8cc";

            _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_" + affection));
        }

        private void FailWithoutMicrophone(string message)
        {
            _recording = false;
            _finished = true;
            _soundEffects?.PlayMistake();
            StopMicrophone();

            _statusText.text = message;
            _resultPanel.SetActive(true);
            _resultText.text = message + "\n\nWindows \uae30\ubcf8 \ub9c8\uc774\ud06c\ub97c \ud655\uc778\ud574\uc918.";
            _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_no_mic"));
        }

        private IEnumerator CompleteAfterDelay(string resultKey)
        {
            yield return new WaitForSeconds(3f);
            Completed?.Invoke(resultKey);
        }

        private static string GetShoutRank(float value)
        {
            if (value >= ExplosionDb)
            {
                return "사랑 폭발";
            }

            if (value >= GoodDb)
            {
                return "좋음";
            }

            if (value >= TargetDb)
            {
                return "성공";
            }

            return "작게 말함";
        }

        private static Color GetRankColor(float value)
        {
            if (value >= ExplosionDb)
            {
                return SharedMiniGameUi.DeepPink;
            }

            if (value >= GoodDb)
            {
                return SharedMiniGameUi.Accent;
            }

            if (value >= TargetDb)
            {
                return SharedMiniGameUi.Success;
            }

            return SharedMiniGameUi.Muted;
        }

        private void StopMicrophone()
        {
            if (_completionRoutine != null)
            {
                StopCoroutine(_completionRoutine);
                _completionRoutine = null;
            }

            if (_microphoneClip != null)
            {
                Microphone.End(null);
                _microphoneClip = null;
            }
        }

        private void ClearChildren()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }
    }
}
