using System;
using System.Collections;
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
                sceneId = request.SceneId ?? string.Empty,
                situation = request.Situation ?? string.Empty,
                npcLine = request.NpcLine ?? string.Empty,
                scoreGuide = request.ScoreGuide ?? string.Empty,
                speakerName = request.SpeakerName ?? string.Empty,
                targetName = request.TargetName ?? string.Empty,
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

        [Serializable]
        private sealed class TextScorePayload
        {
            public string sceneId;
            public string situation;
            public string npcLine;
            public string scoreGuide;
            public string speakerName;
            public string targetName;
            public string transcript;
        }
    }
}
