using System;
using UnityEngine;

namespace MyFirst3D.InteractiveNovel.Voice
{
    [Serializable]
    public sealed class VoiceScoreRequest
    {
        [Tooltip("Story or scene identifier. Used only as context for the scoring server.")]
        public string SceneId = "scene_001";

        [Tooltip("Current situation shown to the player before they speak.")]
        [TextArea(2, 5)]
        public string Situation;

        [Tooltip("The NPC line immediately before the player speaks.")]
        [TextArea(1, 4)]
        public string NpcLine;

        [Tooltip("Extra scoring criteria for this exact moment.")]
        [TextArea(2, 6)]
        public string ScoreGuide;

        public string SpeakerName = "Player";
        public string TargetName = "Target";
    }
}
