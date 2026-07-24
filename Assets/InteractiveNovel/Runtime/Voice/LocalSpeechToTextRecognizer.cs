using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Whisper;

namespace MyFirst3D.InteractiveNovel.Voice
{
    public sealed class LocalSpeechToTextRecognizer : MonoBehaviour
    {
        [Header("Recording")]
        [SerializeField] private VoiceRecorder recorder;
        [SerializeField] private float minimumAudioSecondsForWhisper = 2f;
        [SerializeField] private float trailingSilenceSeconds = 0.25f;

        [Header("Voice Activity")]
        [SerializeField] private bool skipWhisperWhenNoSpeech = true;
        [SerializeField] private float speechWindowSeconds = 0.02f;
        [SerializeField] private float speechRmsThreshold = 0.008f;
        [SerializeField] private float speechPeakThreshold = 0.03f;
        [SerializeField] private float minimumSpeechSeconds = 0.12f;

        [Header("Whisper")]
        [SerializeField] private WhisperManager whisperManager;
        [SerializeField] private string language = "ko";
        [SerializeField] private string initialPrompt = "";

        private string _currentText;

        public bool IsListening => recorder != null && recorder.IsRecording;
        public string CurrentText => _currentText;

        private void Awake()
        {
            recorder ??= GetComponent<VoiceRecorder>();
            recorder ??= gameObject.AddComponent<VoiceRecorder>();

            whisperManager ??= GetComponent<WhisperManager>();

            ApplyWhisperSettings();
            PrewarmWhisperModel();
        }

        public bool TryStartListening(out string error)
        {
            error = null;

            if (!ValidateWhisperModel(out error))
            {
                return false;
            }

            _currentText = string.Empty;
            ApplyWhisperSettings();
            PrewarmWhisperModel();

            if (!recorder.TryStartRecording(out error))
            {
                return false;
            }

            return true;
        }

        public IEnumerator StopListening(
            Action<VoiceTranscriptionResult> onSuccess,
            Action<string> onError)
        {
            if (recorder == null || !recorder.IsRecording)
            {
                onError?.Invoke("Whisper STT recording has not started.");
                yield break;
            }

            if (!recorder.TryStopRecording(out var recording, out var stopError))
            {
                onError?.Invoke(stopError);
                yield break;
            }

            if (!TryGetSamples(
                    recording,
                    out var samples,
                    out var sampleRate,
                    out var channels,
                    out var hasSpeech,
                    out var sampleError))
            {
                onError?.Invoke(sampleError);
                yield break;
            }

            if (!hasSpeech)
            {
                _currentText = string.Empty;
                onSuccess?.Invoke(new VoiceTranscriptionResult
                {
                    transcript = string.Empty
                });
                yield break;
            }

            ApplyWhisperSettings();
            PrewarmWhisperModel();
            var task = whisperManager.GetTextAsync(samples, sampleRate, channels);
            yield return WaitForWhisper(task);

            if (task.IsFaulted)
            {
                onError?.Invoke($"Whisper transcription failed: {task.Exception?.GetBaseException().Message}");
                yield break;
            }

            var result = task.Result;
            var transcript = CleanWhisperTranscript(result?.Result);
            _currentText = transcript;

            onSuccess?.Invoke(new VoiceTranscriptionResult
            {
                transcript = transcript
            });
        }

        private void ApplyWhisperSettings()
        {
            if (whisperManager == null)
            {
                return;
            }

            whisperManager.language = language;
            whisperManager.translateToEnglish = false;
            whisperManager.initialPrompt = initialPrompt;
        }

        private void PrewarmWhisperModel()
        {
            if (whisperManager == null || whisperManager.IsLoaded || whisperManager.IsLoading)
            {
                return;
            }

            _ = whisperManager.InitModel();
        }

        private bool ValidateWhisperModel(out string error)
        {
            error = null;

            if (whisperManager == null)
            {
                error = "WhisperManager is missing.";
                return false;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            var modelPath = whisperManager.IsModelPathInStreamingAssets
                ? Path.Combine(Application.streamingAssetsPath, whisperManager.ModelPath)
                : whisperManager.ModelPath;

            if (File.Exists(modelPath))
            {
                return true;
            }

            error = $"Whisper model file was not found: {modelPath}";
            return false;
#endif
        }

        private bool TryGetSamples(
            VoiceRecorder.RecordedVoice recording,
            out float[] samples,
            out int sampleRate,
            out int channels,
            out bool hasSpeech,
            out string error)
        {
            samples = null;
            sampleRate = 0;
            channels = 0;
            hasSpeech = false;
            error = null;

            var clip = recording?.Clip;
            if (clip == null)
            {
                error = "Recorded AudioClip is null.";
                return false;
            }

            channels = Mathf.Max(1, clip.channels);
            sampleRate = clip.frequency;
            var samplesPerChannel = Mathf.Clamp(recording.SamplesPerChannel, 0, clip.samples);
            var sampleCount = samplesPerChannel * channels;
            if (sampleCount <= 0)
            {
                error = "Recorded voice is empty.";
                return false;
            }

            var recordedSamples = new float[sampleCount];
            clip.GetData(recordedSamples, 0);

            hasSpeech = !skipWhisperWhenNoSpeech || HasSpeech(recordedSamples, sampleRate, channels);
            if (!hasSpeech)
            {
                samples = Array.Empty<float>();
                return true;
            }

            var minimumSampleCount = Mathf.CeilToInt(Mathf.Max(0f, minimumAudioSecondsForWhisper) * sampleRate) * channels;
            var trailingSilenceSampleCount = Mathf.CeilToInt(Mathf.Max(0f, trailingSilenceSeconds) * sampleRate) * channels;
            var outputSampleCount = Mathf.Max(sampleCount + trailingSilenceSampleCount, minimumSampleCount);

            // Whisper.cpp can return no segments for very short clips, so pad lightly.
            samples = new float[outputSampleCount];
            Array.Copy(recordedSamples, samples, sampleCount);
            return true;
        }

        private bool HasSpeech(float[] samples, int sampleRate, int channels)
        {
            var totalFrames = samples.Length / channels;
            if (totalFrames <= 0)
            {
                return false;
            }

            var sumSquares = 0f;
            var peak = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var amplitude = Mathf.Abs(samples[i]);
                peak = Mathf.Max(peak, amplitude);
                sumSquares += samples[i] * samples[i];
            }

            var rms = Mathf.Sqrt(sumSquares / samples.Length);
            if (peak < speechPeakThreshold || rms < speechRmsThreshold * 0.5f)
            {
                return false;
            }

            var windowFrames = Mathf.Max(1, Mathf.RoundToInt(sampleRate * Mathf.Max(0.005f, speechWindowSeconds)));
            var voicedFrames = 0;
            for (var frameStart = 0; frameStart < totalFrames; frameStart += windowFrames)
            {
                var frameEnd = Mathf.Min(totalFrames, frameStart + windowFrames);
                var windowSumSquares = 0f;
                var windowSampleCount = (frameEnd - frameStart) * channels;

                for (var frame = frameStart; frame < frameEnd; frame++)
                {
                    var sampleOffset = frame * channels;
                    for (var channel = 0; channel < channels; channel++)
                    {
                        var sample = samples[sampleOffset + channel];
                        windowSumSquares += sample * sample;
                    }
                }

                var windowRms = Mathf.Sqrt(windowSumSquares / windowSampleCount);
                if (windowRms >= speechRmsThreshold)
                {
                    voicedFrames += frameEnd - frameStart;
                }
            }

            var voicedSeconds = (float)voicedFrames / sampleRate;
            return voicedSeconds >= minimumSpeechSeconds;
        }

        private static string CleanWhisperTranscript(string text)
        {
            var transcript = text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(transcript))
            {
                return string.Empty;
            }

            var compact = transcript
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace(".", string.Empty)
                .Replace(",", string.Empty)
                .Replace("\u2026", string.Empty);

            if (compact.Length > 0 && compact.Replace("\uB05D", string.Empty).Length == 0)
            {
                return string.Empty;
            }

            return transcript;
        }

        private static IEnumerator WaitForWhisper(Task<WhisperResult> task)
        {
            while (!task.IsCompleted)
            {
                yield return null;
            }
        }
    }
}
