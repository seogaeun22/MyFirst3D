using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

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
        private const float MeterWidth = 980f;

        private readonly float[] _sampleBuffer = new float[SampleWindow];

        private RectTransform _root;
        private RectTransform _auraRect;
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
            _statusText.text = "\uc9c0\uae08 \uc678\uccd0!  \uc0ac\ub791\ud574!!";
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
            WordSentenceClickUi.Stretch(_root, 0f, 0f, 0f, 0f);

            var background = WordSentenceClickUi.AddPanel("Background", _root, WordSentenceClickUi.Ink);
            WordSentenceClickUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var auraImage = WordSentenceClickUi.AddCircle("Voice Aura", _root, new Color(1f, 0.72f, 0.82f, 0.18f), true);
            _auraImage = auraImage;
            _auraRect = auraImage.rectTransform;
            WordSentenceClickUi.Center(_auraRect, new Vector2(560f, 560f), new Vector2(0f, 28f));
            _auraRect.SetSiblingIndex(1);

            var title = WordSentenceClickUi.AddText(
                "Title",
                _root,
                "\uc0ac\ub791\ud574!!",
                82,
                TextAnchor.MiddleCenter,
                new Color(0.79f, 0.09f, 0.33f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(960f, 120f), new Vector2(0f, 268f));

            _statusText = WordSentenceClickUi.AddText(
                "Status",
                _root,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Center(_statusText.rectTransform, new Vector2(1200f, 64f), new Vector2(0f, 158f));

            _countdownText = WordSentenceClickUi.AddText(
                "Countdown",
                _root,
                "3.0",
                118,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Gold,
                FontStyle.Bold);
            WordSentenceClickUi.Center(_countdownText.rectTransform, new Vector2(520f, 150f), new Vector2(0f, 32f));

            _rankText = WordSentenceClickUi.AddText(
                "Shout Rank",
                _root,
                "준비",
                42,
                TextAnchor.MiddleCenter,
                new Color(0.9f, 0.2f, 0.43f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(_rankText.rectTransform, new Vector2(860f, 64f), new Vector2(0f, -54f));

            var meterFrame = WordSentenceClickUi.AddRoundedPanel("Decibel Meter", _root, new Color(1f, 0.89f, 0.93f, 1f));
            WordSentenceClickUi.Center(meterFrame.rectTransform, new Vector2(MeterWidth, 62f), new Vector2(0f, -112f));
            var meterOutline = meterFrame.gameObject.AddComponent<Outline>();
            meterOutline.effectColor = new Color(0.9f, 0.2f, 0.43f, 0.35f);
            meterOutline.effectDistance = new Vector2(2f, -2f);

            var meterFillImage = WordSentenceClickUi.AddRoundedPanel("Decibel Meter Fill", meterFrame.rectTransform, new Color(0.9f, 0.2f, 0.43f, 1f));
            _meterFillImage = meterFillImage;
            _meterFill = meterFillImage.rectTransform;
            _meterFill.anchorMin = new Vector2(0f, 0.5f);
            _meterFill.anchorMax = new Vector2(0f, 0.5f);
            _meterFill.pivot = new Vector2(0f, 0.5f);
            _meterFill.anchoredPosition = new Vector2(8f, 0f);
            _meterFill.sizeDelta = new Vector2(0f, 46f);

            _peakMarker = WordSentenceClickUi.AddPillPanel("Peak Marker", meterFrame.rectTransform, new Color(0.79f, 0.09f, 0.33f, 1f)).rectTransform;
            WordSentenceClickUi.Center(_peakMarker, new Vector2(8f, 74f), new Vector2(-(MeterWidth - 16f) * 0.5f, 0f));

            _currentDbText = WordSentenceClickUi.AddText(
                "Current Decibel",
                _root,
                string.Empty,
                32,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Center(_currentDbText.rectTransform, new Vector2(900f, 60f), new Vector2(0f, -190f));

            _maxDbText = WordSentenceClickUi.AddText(
                "Max Decibel",
                _root,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                new Color(0.79f, 0.09f, 0.33f, 1f),
                FontStyle.Bold);
            WordSentenceClickUi.Center(_maxDbText.rectTransform, new Vector2(1000f, 64f), new Vector2(0f, -258f));

            var hint = WordSentenceClickUi.AddText(
                "Hint",
                _root,
                "3\ucd08 \ub3d9\uc548 Windows \uae30\ubcf8 \ub9c8\uc774\ud06c\uc5d0 \ub300\uace0 \uc678\uccd0.",
                22,
                TextAnchor.MiddleCenter,
                new Color(0.56f, 0.5f, 0.54f, 1f));
            WordSentenceClickUi.Center(hint.rectTransform, new Vector2(1200f, 48f), new Vector2(0f, -344f));

            var resultImage = WordSentenceClickUi.AddRoundedPanel("Result Panel", _root, Color.white);
            _resultPanel = resultImage.gameObject;
            WordSentenceClickUi.Center(resultImage.rectTransform, new Vector2(780f, 310f), Vector2.zero);
            var resultOutline = resultImage.gameObject.AddComponent<Outline>();
            resultOutline.effectColor = new Color(0.9f, 0.2f, 0.43f, 0.5f);
            resultOutline.effectDistance = new Vector2(3f, -3f);
            _resultPanel.SetActive(false);

            _resultText = WordSentenceClickUi.AddText(
                "Result Text",
                resultImage.transform,
                string.Empty,
                38,
                TextAnchor.MiddleCenter,
                WordSentenceClickUi.Paper,
                FontStyle.Bold);
            WordSentenceClickUi.Stretch(_resultText.rectTransform, 34f, 34f, 28f, 28f);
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
            if (_meterFill == null)
            {
                return;
            }

            var clamped = Mathf.Clamp01(normalized);
            _meterFill.sizeDelta = new Vector2((MeterWidth - 16f) * clamped, Mathf.Lerp(46f, 56f, clamped));
            if (_meterFillImage != null)
            {
                _meterFillImage.color = GetRankColor(clamped * 100f);
            }
        }

        private void SetPeakMarker(float normalized)
        {
            if (_peakMarker == null)
            {
                return;
            }

            var clamped = Mathf.Clamp01(normalized);
            var x = Mathf.Lerp(-(MeterWidth - 16f) * 0.5f, (MeterWidth - 16f) * 0.5f, clamped);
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
            _auraImage.color = new Color(1f, 0.72f, 0.82f, Mathf.Lerp(0.1f, 0.34f, Mathf.Max(current, peak * 0.6f)));
        }

        private void FinishRound()
        {
            _recording = false;
            _finished = true;
            _soundEffects?.PlaySuccess();
            StopMicrophone();

            var affection = Mathf.RoundToInt(_maxGameDb);
            _statusText.text = "\uce21\uc815 \uc644\ub8cc";
            _countdownText.text = "0.0";
            SetMeter(_maxGameDb / 100f);

            var rank = GetShoutRank(_maxGameDb);
            _resultPanel.SetActive(true);
            _resultText.text =
                rank + "\n\n" +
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
            if (value >= 86f)
            {
                return "사랑 폭발";
            }

            if (value >= 68f)
            {
                return "좋음";
            }

            if (value >= 45f)
            {
                return "성공";
            }

            return "작게 말함";
        }

        private static Color GetRankColor(float value)
        {
            if (value >= 86f)
            {
                return new Color(0.79f, 0.09f, 0.33f, 1f);
            }

            if (value >= 68f)
            {
                return new Color(1f, 0.36f, 0.6f, 1f);
            }

            if (value >= 45f)
            {
                return new Color(0.96f, 0.48f, 0.63f, 1f);
            }

            return new Color(0.56f, 0.5f, 0.54f, 1f);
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
