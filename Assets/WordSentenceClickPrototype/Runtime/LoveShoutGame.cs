using System;
using System.Collections;
using System.Text;
using MyFirst3D.InteractiveNovel.Voice;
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
        private const int ClipSeconds = 6;
        private const int SampleWindow = 1024;
        private const float MinimumDbfs = -60f;
        private const float RequiredGameDb = 100f;
        private const float TargetWordSimilarityThreshold = 0.5f;
        private const float PhraseDecibelPaddingSeconds = 0.18f;
        private const string DefaultTargetPhrase = "좋아해";
        private const float TargetDb = RequiredGameDb;
        private const float GoodDb = RequiredGameDb;
        private const float ExplosionDb = RequiredGameDb;

        [SerializeField] private string targetPhrase = DefaultTargetPhrase;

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
        private LocalSpeechToTextRecognizer _speechToText;
        private VoiceApiClient _voiceApiClient;
        private readonly VoiceScoreRequest _targetSimilarityRequest = new VoiceScoreRequest
        {
            SceneId = "love_shout_target_phrase",
            SpeakerName = "Player",
            TargetName = DefaultTargetPhrase
        };

        public event Action<string> Completed;

        public void Begin()
        {
            _root = GetComponent<RectTransform>();
            ClearChildren();
            BuildUi();
            ResetRound();
            _soundEffects = MiniGameSoundEffects.CreateCute(gameObject);
            _speechToText = GetComponent<LocalSpeechToTextRecognizer>() ?? gameObject.AddComponent<LocalSpeechToTextRecognizer>();
            _speechToText.ConfigureInitialPrompt(GetTargetPhrase());
            _voiceApiClient = GetComponent<VoiceApiClient>() ?? gameObject.AddComponent<VoiceApiClient>();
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
            _statusText.text = "지금 외쳐!  " + GetTargetPhrase() + "!!";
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
                GetTargetPhrase() + "!!",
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
                "3초 동안 Windows 기본 마이크에 대고 \"" + GetTargetPhrase() + "\"를 크게 외쳐.  목표 " + RequiredGameDb.ToString("0") + " dB",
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
            var recording = CaptureMicrophoneRecording();

            _statusText.text = "\uce21\uc815 \uc644\ub8cc";
            _countdownText.text = "0.0";
            SetMeter(_maxGameDb / 100f);

            var rank = GetShoutRank(_maxGameDb);
            _resultPanel.SetActive(true);
            _resultText.text =
                rank + "\n\n" +
                "\ucd5c\uace0 \ub370\uc2dc\ubca8\n" +
                _maxGameDb.ToString("0.0") + " dB\n\n" +
                "말한 단어 확인 중...";

            if (recording == null || _speechToText == null)
            {
                CompleteWithSpeechFailure("녹음 데이터를 읽지 못했어.");
                return;
            }

            _statusText.text = "말한 단어 확인 중...";
            StartCoroutine(TranscribeAndComplete(recording));
        }

        private IEnumerator TranscribeAndComplete(VoiceRecorder.RecordedVoice recording)
        {
            VoiceTranscriptionResult transcription = null;
            string transcriptionError = null;

            yield return _speechToText.TranscribeRecording(
                recording,
                result => transcription = result,
                error => transcriptionError = error);

            if (!string.IsNullOrWhiteSpace(transcriptionError))
            {
                CompleteWithSpeechFailure(transcriptionError);
                yield break;
            }

            var transcript = transcription?.transcript?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(transcript))
            {
                CompleteWithSpeechFailure("STT가 문장을 인식하지 못했어.");
                yield break;
            }

            _statusText.text = "LLM으로 단어 유사도 확인 중...";
            _resultText.text =
                "들은 말\n" +
                transcript + "\n\n" +
                "목표 단어와의 유사도 확인 중...";

            VoiceScoreResult scoreResult = null;
            string scoreError = null;
            yield return _voiceApiClient.ScoreTranscript(
                transcript,
                BuildTargetSimilarityRequest(GetTargetPhrase()),
                result => scoreResult = result,
                error => scoreError = error);

            if (!string.IsNullOrWhiteSpace(scoreError))
            {
                CompleteWithSpeechFailure("LLM 유사도 확인 실패: " + scoreError);
                yield break;
            }

            var llmSimilarity = NormalizeSimilarityScore(scoreResult?.score ?? 0f);
            if (llmSimilarity < TargetWordSimilarityThreshold)
            {
                _soundEffects?.PlayMistake();
                _statusText.text = "단어가 달라.";
                _resultText.text =
                    "들은 말: " + transcript + "\n" +
                    "목표 단어: " + GetTargetPhrase() + "\n" +
                    "LLM 유사도 " + Mathf.RoundToInt(llmSimilarity * 100f) + "%\n\n" +
                    "더 정확히 \"" + GetTargetPhrase() + "\"라고 외쳐줘.";
                _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_word_mismatch"));
                yield break;
            }

            var targetSegment = FindBestTargetSegment(transcription, GetTargetPhrase(), recording);
            var targetDb = CalculatePeakGameDb(recording, targetSegment.StartSeconds, targetSegment.EndSeconds);
            var targetRank = GetShoutRank(targetDb);
            if (targetDb < RequiredGameDb)
            {
                _soundEffects?.PlayMistake();
                _statusText.text = "소리가 작아.";
                _resultText.text =
                    "들은 말: " + transcript + "\n" +
                    "LLM 유사도 " + Mathf.RoundToInt(llmSimilarity * 100f) + "%\n\n" +
                    "인식 구간: " + targetSegment.Text + "\n" +
                    "구간 최고 데시벨\n" +
                    targetDb.ToString("0.0") + " dB\n\n" +
                    "\"" + GetTargetPhrase() + "\" 부분을 더 크게 외쳐줘.";
                _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_loudness_failed"));
                yield break;
            }

            _soundEffects?.PlaySuccess();
            _statusText.text = "성공!";
            _resultText.text =
                targetRank + "\n\n" +
                "들은 말: " + transcript + "\n" +
                "LLM 유사도 " + Mathf.RoundToInt(llmSimilarity * 100f) + "%\n\n" +
                "인식 구간 최고 데시벨\n" +
                targetDb.ToString("0.0") + " dB";
            _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_" + Mathf.RoundToInt(targetDb)));
        }

        private void CompleteWithSpeechFailure(string message)
        {
            _soundEffects?.PlayMistake();
            _statusText.text = "음성 인식 실패";
            _resultPanel.SetActive(true);
            _resultText.text =
                "음성 인식 실패\n\n" +
                message + "\n\n" +
                "다시 \"" + GetTargetPhrase() + "\"를 크게 외쳐줘.";
            _completionRoutine = StartCoroutine(CompleteAfterDelay("love_shout_stt_failed"));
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

        private VoiceRecorder.RecordedVoice CaptureMicrophoneRecording()
        {
            if (_microphoneClip == null)
            {
                return null;
            }

            var samplesPerChannel = Microphone.GetPosition(null);
            Microphone.End(null);

            if (samplesPerChannel <= 0)
            {
                samplesPerChannel = Mathf.Min(_microphoneClip.samples, Mathf.CeilToInt(RecordSeconds * SampleRate));
            }

            var recording = new VoiceRecorder.RecordedVoice
            {
                Clip = _microphoneClip,
                SamplesPerChannel = samplesPerChannel
            };
            _microphoneClip = null;
            return recording;
        }

        private string GetTargetPhrase()
        {
            return string.IsNullOrWhiteSpace(targetPhrase) ? DefaultTargetPhrase : targetPhrase.Trim();
        }

        private VoiceScoreRequest BuildTargetSimilarityRequest(string target)
        {
            _targetSimilarityRequest.TargetName = target;
            _targetSimilarityRequest.Situation =
                "A player shouted a Korean phrase into a microphone for a short love confession mini game.";
            _targetSimilarityRequest.ScoreGuide =
                "Score how similar the transcript is to the target phrase \"" + target + "\". " +
                "Use the normal numeric score from 0.0 to 10.0. " +
                "10.0 means the transcript clearly contains the exact phrase or a natural close variant such as polite speech. " +
                "5.0 means it is plausibly similar in meaning or pronunciation. " +
                "Below 5.0 means it should fail.";
            return _targetSimilarityRequest;
        }

        private static float NormalizeSimilarityScore(float score)
        {
            if (float.IsNaN(score) || float.IsInfinity(score))
            {
                return 0f;
            }

            if (score > 10f)
            {
                return Mathf.Clamp01(score / 100f);
            }

            if (score > 1f)
            {
                return Mathf.Clamp01(score / 10f);
            }

            return Mathf.Clamp01(score);
        }

        private static TargetSpeechSegment FindBestTargetSegment(
            VoiceTranscriptionResult transcription,
            string target,
            VoiceRecorder.RecordedVoice recording)
        {
            var fullDuration = GetRecordingDurationSeconds(recording);
            var fallback = new TargetSpeechSegment
            {
                Text = transcription?.transcript?.Trim() ?? string.Empty,
                StartSeconds = 0f,
                EndSeconds = fullDuration
            };

            var segments = transcription?.segments;
            if (segments == null || segments.Length == 0)
            {
                return fallback;
            }

            var bestScore = -1f;
            var best = fallback;
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (segment == null || string.IsNullOrWhiteSpace(segment.text))
                {
                    continue;
                }

                var score = CalculateBestSimilarity(NormalizeSpeechText(segment.text), NormalizeSpeechText(target));
                if (score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                best = new TargetSpeechSegment
                {
                    Text = segment.text.Trim(),
                    StartSeconds = Mathf.Max(0f, segment.startSeconds - PhraseDecibelPaddingSeconds),
                    EndSeconds = Mathf.Min(fullDuration, segment.endSeconds + PhraseDecibelPaddingSeconds)
                };
            }

            return best;
        }

        private static float CalculatePeakGameDb(
            VoiceRecorder.RecordedVoice recording,
            float startSeconds,
            float endSeconds)
        {
            var clip = recording?.Clip;
            if (clip == null)
            {
                return 0f;
            }

            var channels = Mathf.Max(1, clip.channels);
            var samplesPerChannel = Mathf.Clamp(recording.SamplesPerChannel, 0, clip.samples);
            if (samplesPerChannel <= 0)
            {
                return 0f;
            }

            var startFrame = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, startSeconds) * clip.frequency), 0, samplesPerChannel - 1);
            var endFrame = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(startSeconds, endSeconds) * clip.frequency), startFrame + 1, samplesPerChannel);
            var frameCount = Mathf.Max(1, endFrame - startFrame);
            var sampleCount = frameCount * channels;
            var samples = new float[sampleCount];
            clip.GetData(samples, startFrame);

            var windowFrames = Mathf.Min(SampleWindow, frameCount);
            var stepFrames = Mathf.Max(1, windowFrames / 2);
            var peakDb = 0f;
            for (var frameStart = 0; frameStart < frameCount; frameStart += stepFrames)
            {
                var frameEnd = Mathf.Min(frameCount, frameStart + windowFrames);
                var windowSampleCount = Mathf.Max(1, (frameEnd - frameStart) * channels);
                var sum = 0f;
                for (var frame = frameStart; frame < frameEnd; frame++)
                {
                    var sampleOffset = frame * channels;
                    for (var channel = 0; channel < channels; channel++)
                    {
                        var sample = samples[sampleOffset + channel];
                        sum += sample * sample;
                    }
                }

                var rms = Mathf.Sqrt(sum / windowSampleCount);
                var dbfs = rms > 0.00001f ? 20f * Mathf.Log10(rms) : MinimumDbfs;
                peakDb = Mathf.Max(peakDb, ConvertToGameDecibels(dbfs));
            }

            return peakDb;
        }

        private static float GetRecordingDurationSeconds(VoiceRecorder.RecordedVoice recording)
        {
            var clip = recording?.Clip;
            if (clip == null || clip.frequency <= 0)
            {
                return RecordSeconds;
            }

            var samplesPerChannel = Mathf.Clamp(recording.SamplesPerChannel, 0, clip.samples);
            return samplesPerChannel > 0 ? (float)samplesPerChannel / clip.frequency : clip.length;
        }

        private static bool IsTargetPhraseMatch(string transcript, string target, out float similarity)
        {
            var normalizedTranscript = NormalizeSpeechText(transcript);
            var normalizedTarget = NormalizeSpeechText(target);
            similarity = CalculateBestSimilarity(normalizedTranscript, normalizedTarget);

            return !string.IsNullOrEmpty(normalizedTarget) &&
                   !string.IsNullOrEmpty(normalizedTranscript) &&
                   similarity >= TargetWordSimilarityThreshold;
        }

        private static float CalculateBestSimilarity(string transcript, string target)
        {
            if (string.IsNullOrEmpty(transcript) || string.IsNullOrEmpty(target))
            {
                return 0f;
            }

            if (transcript.Contains(target))
            {
                return 1f;
            }

            if (transcript.Length <= target.Length)
            {
                return CalculateSimilarity(transcript, target);
            }

            var best = 0f;
            for (var i = 0; i <= transcript.Length - target.Length; i++)
            {
                best = Mathf.Max(best, CalculateSimilarity(transcript.Substring(i, target.Length), target));
            }

            return best;
        }

        private static float CalculateSimilarity(string left, string right)
        {
            var maxLength = Mathf.Max(left.Length, right.Length);
            if (maxLength == 0)
            {
                return 1f;
            }

            return 1f - (float)CalculateEditDistance(left, right) / maxLength;
        }

        private static int CalculateEditDistance(string left, string right)
        {
            var previous = new int[right.Length + 1];
            var current = new int[right.Length + 1];

            for (var j = 0; j <= right.Length; j++)
            {
                previous[j] = j;
            }

            for (var i = 1; i <= left.Length; i++)
            {
                current[0] = i;
                for (var j = 1; j <= right.Length; j++)
                {
                    var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                    current[j] = Mathf.Min(
                        Mathf.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + cost);
                }

                var temp = previous;
                previous = current;
                current = temp;
            }

            return previous[right.Length];
        }

        private static string NormalizeSpeechText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(char.ToLowerInvariant(c));
                }
            }

            return builder.ToString();
        }

        private struct TargetSpeechSegment
        {
            public string Text;
            public float StartSeconds;
            public float EndSeconds;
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
