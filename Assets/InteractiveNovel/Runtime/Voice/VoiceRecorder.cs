using System;
using UnityEngine;

namespace MyFirst3D.InteractiveNovel.Voice
{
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
