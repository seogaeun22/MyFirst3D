using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace MyFirst3D.InteractiveNovel.Voice
{
    public sealed class VoiceScoreController : MonoBehaviour
    {
        [Serializable]
        public sealed class VoiceScoreResultEvent : UnityEvent<VoiceScoreResult>
        {
        }

        [Serializable]
        public sealed class VoiceErrorEvent : UnityEvent<string>
        {
        }

        [SerializeField] private LocalSpeechToTextRecognizer speechToText;
        [SerializeField] private VoiceApiClient apiClient;
        [SerializeField] private VoiceScoreRequest request = new();

        [Header("Events")]
        [SerializeField] private VoiceScoreResultEvent completed = new();
        [SerializeField] private VoiceErrorEvent failed = new();

        public event Action<VoiceScoreResult> Completed;
        public event Action<string> Failed;

        public VoiceScoreRequest Request => request;
        private bool _isScoring;

        public void StartRecording()
        {
            speechToText ??= GetComponent<LocalSpeechToTextRecognizer>();
            speechToText ??= gameObject.AddComponent<LocalSpeechToTextRecognizer>();

            if (!speechToText.TryStartListening(out var error))
            {
                HandleError(error);
            }
        }

        public void StopRecordingAndScore()
        {
            if (_isScoring)
            {
                return;
            }

            speechToText ??= GetComponent<LocalSpeechToTextRecognizer>();
            apiClient ??= GetComponent<VoiceApiClient>();

            if (speechToText == null || apiClient == null)
            {
                HandleError("LocalSpeechToTextRecognizer or VoiceApiClient is missing.");
                return;
            }

            _isScoring = true;
            StartCoroutine(StopLocalSpeechAndScore());
        }

        private IEnumerator StopLocalSpeechAndScore()
        {
            VoiceTranscriptionResult transcription = null;
            string transcriptionError = null;

            yield return speechToText.StopListening(
                result => transcription = result,
                error => transcriptionError = error);

            if (!string.IsNullOrWhiteSpace(transcriptionError))
            {
                _isScoring = false;
                HandleError(transcriptionError);
                yield break;
            }

            var transcript = transcription?.transcript?.Trim();
            if (string.IsNullOrEmpty(transcript))
            {
                _isScoring = false;
                HandleError("Local STT returned an empty transcript.");
                yield break;
            }

            yield return apiClient.ScoreTranscript(
                transcript,
                request,
                result =>
                {
                    _isScoring = false;
                    HandleSuccess(result);
                },
                error =>
                {
                    _isScoring = false;
                    HandleError(error);
                });
        }

        private void HandleSuccess(VoiceScoreResult result)
        {
            completed.Invoke(result);
            Completed?.Invoke(result);

            Debug.Log(
                $"Voice score completed. transcript='{result.transcript}', score={result.score:0.0}, reason='{result.reason}'",
                this);
        }

        private void HandleError(string message)
        {
            failed.Invoke(message);
            Failed?.Invoke(message);
            Debug.LogError(message, this);
        }
    }
}
