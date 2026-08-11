using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MyFirst3D.InteractiveNovel.Voice
{
#if UNITY_WEBGL && !UNITY_EDITOR
    public static class Microphone
    {
        private static AudioClip _clip;
        private static bool _recording;

        public static string[] devices => WebGLMicrophoneIsSupported() != 0
            ? new[] { "Browser microphone" }
            : Array.Empty<string>();

        public static string LastError => WebGLMicrophoneGetError() switch
        {
            1 => "브라우저가 마이크를 지원하지 않아.",
            2 => "마이크 권한이 거부됐어.",
            3 => "마이크를 시작하지 못했어.",
            _ => string.Empty
        };

        public static AudioClip Start(string deviceName, bool loop, int lengthSec, int frequency)
        {
            if (devices.Length == 0)
            {
                return null;
            }

            End(deviceName);
            _clip = AudioClip.Create("WebGL microphone", lengthSec * frequency, 1, frequency, false);
            _recording = true;
            WebGLMicrophoneStart(lengthSec, frequency);
            return _clip;
        }

        public static bool IsRecording(string deviceName) =>
            _recording && WebGLMicrophoneGetError() == 0;

        public static int GetPosition(string deviceName) =>
            _recording ? Mathf.Max(0, WebGLMicrophoneGetPosition()) : 0;

        public static int GetLatestSamples(float[] destination) =>
            destination == null ? 0 : WebGLMicrophoneReadLatest(destination, destination.Length);

        public static void End(string deviceName)
        {
            if (!_recording)
            {
                return;
            }

            WebGLMicrophoneStop();
            _recording = false;

            if (_clip == null)
            {
                return;
            }

            var samples = new float[_clip.samples];
            WebGLMicrophoneReadAll(samples, samples.Length);
            _clip.SetData(samples, 0);
        }

        [DllImport("__Internal")]
        private static extern int WebGLMicrophoneIsSupported();

        [DllImport("__Internal")]
        private static extern void WebGLMicrophoneStart(int lengthSec, int sampleRate);

        [DllImport("__Internal")]
        private static extern int WebGLMicrophoneGetPosition();

        [DllImport("__Internal")]
        private static extern int WebGLMicrophoneGetError();

        [DllImport("__Internal")]
        private static extern int WebGLMicrophoneReadLatest(float[] destination, int length);

        [DllImport("__Internal")]
        private static extern int WebGLMicrophoneReadAll(float[] destination, int length);

        [DllImport("__Internal")]
        private static extern void WebGLMicrophoneStop();
    }
#endif

    public sealed class VoiceRecorder : MonoBehaviour
    {
        [Serializable]
        public sealed class RecordedVoice
        {
            public AudioClip Clip;
            public int SamplesPerChannel;
        }

        [SerializeField] private string microphoneDevice;
        [SerializeField] private int maxRecordingSeconds = 8;
        [SerializeField] private int sampleRate = 16000;

        public bool IsRecording { get; private set; }
        public string ActiveDevice { get; private set; }

        private AudioClip _clip;

        public void StartRecording()
        {
            if (!TryStartRecording(out var error))
            {
                Debug.LogError(error, this);
            }
        }

        public RecordedVoice StopRecording()
        {
            if (!TryStopRecording(out var recording, out var error))
            {
                Debug.LogError(error, this);
            }

            return recording;
        }

        public bool TryStartRecording(out string error)
        {
            error = null;

            if (IsRecording)
            {
                error = "Already recording.";
                return false;
            }

            if (Microphone.devices.Length == 0)
            {
                error = "No microphone device found.";
                return false;
            }

            ActiveDevice = ResolveDeviceName();
            _clip = Microphone.Start(ActiveDevice, false, maxRecordingSeconds, sampleRate);
            IsRecording = _clip != null;

            if (!IsRecording)
            {
                error = "Failed to start microphone recording.";
                return false;
            }

            return true;
        }

        public bool TryStopRecording(out RecordedVoice recording, out string error)
        {
            recording = null;
            error = null;

            if (!IsRecording || _clip == null)
            {
                error = "Recording has not started.";
                return false;
            }

            var wasRecording = Microphone.IsRecording(ActiveDevice);
            var samplesPerChannel = Microphone.GetPosition(ActiveDevice);
            Microphone.End(ActiveDevice);

            IsRecording = false;

            if (samplesPerChannel <= 0 && !wasRecording)
            {
                samplesPerChannel = _clip.samples;
            }

            if (samplesPerChannel <= 0)
            {
                error = "Recorded voice is empty.";
                _clip = null;
                return false;
            }

            recording = new RecordedVoice
            {
                Clip = _clip,
                SamplesPerChannel = samplesPerChannel
            };
            _clip = null;
            return true;
        }

        private string ResolveDeviceName()
        {
            if (!string.IsNullOrWhiteSpace(microphoneDevice))
            {
                foreach (var device in Microphone.devices)
                {
                    if (string.Equals(device, microphoneDevice, StringComparison.Ordinal))
                    {
                        return microphoneDevice;
                    }
                }
            }

            return Microphone.devices[0];
        }
    }
}
