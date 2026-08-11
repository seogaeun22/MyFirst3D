using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace MyFirst3D.InteractiveNovel.Voice
{
    public sealed class VoiceApiClient : MonoBehaviour
    {
        [Header("Endpoints")]
        [SerializeField] private string editorTextScoreEndpointUrl = "http://localhost:3000/api/text-score";
        [SerializeField] private string productionTextScoreEndpointUrl = "https://myfirst3d-voice-score.onrender.com/api/text-score";
        [SerializeField] private bool useProductionEndpointInEditor = true;

        [Header("Request")]
        [SerializeField] private int timeoutSeconds = 40;

        public IEnumerator ScoreTranscript(
            string transcript,
            VoiceScoreRequest request,
            Action<VoiceScoreResult> onSuccess,
            Action<string> onError)
        {
            transcript = transcript?.Trim();
            if (string.IsNullOrEmpty(transcript))
            {
                onError?.Invoke("Transcript is empty.");
                yield break;
            }

            var endpointUrl = ResolveTextScoreEndpointUrl();
            if (string.IsNullOrWhiteSpace(endpointUrl))
            {
                onError?.Invoke("Text score endpoint URL is not configured.");
                yield break;
            }

            var payload = BuildTextScorePayload(request, transcript);
            var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

            using var unityRequest = new UnityWebRequest(endpointUrl, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(body),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = timeoutSeconds
            };
            unityRequest.SetRequestHeader("Content-Type", "application/json");

            yield return unityRequest.SendWebRequest();

            if (unityRequest.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(BuildRequestError(unityRequest));
                yield break;
            }

            var json = unityRequest.downloadHandler.text;
            VoiceScoreResult result;

            try
            {
                result = JsonUtility.FromJson<VoiceScoreResult>(json);
            }
            catch (Exception exception)
            {
                onError?.Invoke($"Failed to parse text score response: {exception.Message}\n{json}");
                yield break;
            }

            if (result == null)
            {
                onError?.Invoke($"Text score response was empty.\n{json}");
                yield break;
            }

            onSuccess?.Invoke(result);
        }

        public IEnumerator TranscribeRecording(
            VoiceRecorder.RecordedVoice recording,
            Action<VoiceTranscriptionResult> onSuccess,
            Action<string> onError)
        {
            if (!TryEncodeWav(recording, out var wav, out var encodeError))
            {
                onError?.Invoke(encodeError);
                yield break;
            }

            var payload = new TranscriptionPayload
            {
                audio = Convert.ToBase64String(wav),
                mimeType = "audio/wav",
                language = "ko"
            };
            var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            var endpointUrl = ResolveTextScoreEndpointUrl().Replace("/api/text-score", "/api/transcribe");

            using var unityRequest = new UnityWebRequest(endpointUrl, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(body),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = timeoutSeconds
            };
            unityRequest.SetRequestHeader("Content-Type", "application/json");

            yield return unityRequest.SendWebRequest();

            if (unityRequest.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(BuildRequestError(unityRequest));
                yield break;
            }

            VoiceTranscriptionResult result;
            try
            {
                result = JsonUtility.FromJson<VoiceTranscriptionResult>(unityRequest.downloadHandler.text);
            }
            catch (Exception exception)
            {
                onError?.Invoke($"Failed to parse transcription response: {exception.Message}");
                yield break;
            }

            if (result == null)
            {
                onError?.Invoke("Transcription response was empty.");
                yield break;
            }

            result.segments ??= Array.Empty<VoiceTranscriptionSegment>();
            onSuccess?.Invoke(result);
        }

        private string ResolveTextScoreEndpointUrl()
        {
#if UNITY_EDITOR
            if (useProductionEndpointInEditor && !string.IsNullOrWhiteSpace(productionTextScoreEndpointUrl))
            {
                return productionTextScoreEndpointUrl;
            }

            return editorTextScoreEndpointUrl;
#else
            return productionTextScoreEndpointUrl;
#endif
        }

        private static TextScorePayload BuildTextScorePayload(VoiceScoreRequest request, string transcript)
        {
            request ??= new VoiceScoreRequest();

            return new TextScorePayload
            {
                situation = request.Situation ?? string.Empty,
                scoreGuide = request.ScoreGuide ?? string.Empty,
                transcript = transcript ?? string.Empty
            };
        }

        private static string BuildRequestError(UnityWebRequest request)
        {
            var message = $"{request.responseCode}: {request.error}";
            var body = request.downloadHandler?.text;

            return string.IsNullOrWhiteSpace(body)
                ? message
                : $"{message}\n{body}";
        }

        private static bool TryEncodeWav(
            VoiceRecorder.RecordedVoice recording,
            out byte[] wav,
            out string error)
        {
            wav = null;
            error = null;
            var clip = recording?.Clip;
            if (clip == null)
            {
                error = "Recorded AudioClip is null.";
                return false;
            }

            var channels = Mathf.Max(1, clip.channels);
            var samplesPerChannel = Mathf.Clamp(recording.SamplesPerChannel, 0, clip.samples);
            if (samplesPerChannel <= 0)
            {
                error = "Recorded voice is empty.";
                return false;
            }

            var samples = new float[samplesPerChannel * channels];
            if (!clip.GetData(samples, 0))
            {
                error = "Failed to read recorded voice.";
                return false;
            }

            wav = EncodePcm16Wav(samples, channels, clip.frequency);
            return true;
        }

        private static byte[] EncodePcm16Wav(float[] samples, int channels, int sampleRate)
        {
            using var stream = new MemoryStream(44 + samples.Length * sizeof(short));
            using var writer = new BinaryWriter(stream);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples.Length * sizeof(short));
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * sizeof(short));
            writer.Write((short)(channels * sizeof(short)));
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length * sizeof(short));

            for (var i = 0; i < samples.Length; i++)
            {
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue));
            }

            return stream.ToArray();
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void VerifyWavEncoder()
        {
            var wav = EncodePcm16Wav(new[] { 0f, 1f }, 1, 16000);
            Debug.Assert(wav.Length == 48 && Encoding.ASCII.GetString(wav, 0, 4) == "RIFF",
                "Voice WAV encoder produced an invalid header.");
        }
#endif

        [Serializable]
        private sealed class TextScorePayload
        {
            public string situation;
            public string scoreGuide;
            public string transcript;
        }

        [Serializable]
        private sealed class TranscriptionPayload
        {
            public string audio;
            public string mimeType;
            public string language;
        }
    }
}
