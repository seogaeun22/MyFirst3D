using System;

namespace MyFirst3D.InteractiveNovel.Voice
{
    [Serializable]
    public sealed class VoiceScoreResult
    {
        public string sceneId;
        public string transcript;
        public float score;
        public string reason;
    }
}
