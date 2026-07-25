using System;

namespace MyFirst3D.InteractiveNovel.Voice
{
    [Serializable]
    public sealed class VoiceTranscriptionResult
    {
        public string transcript;
        public VoiceTranscriptionSegment[] segments;
    }

    [Serializable]
    public sealed class VoiceTranscriptionSegment
    {
        public string text;
        public float startSeconds;
        public float endSeconds;
    }
}
