using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [Serializable]
    public sealed class ThoughtTypingConfig
    {
        public List<ThoughtTypingRound> rounds = new List<ThoughtTypingRound>();

        public ThoughtTypingRound GetRound(int index)
        {
            if (rounds == null || rounds.Count == 0)
            {
                return CreateDefault().rounds[0];
            }

            return rounds[Mathf.Clamp(index, 0, rounds.Count - 1)];
        }

        public static ThoughtTypingConfig CreateDefault()
        {
            return new ThoughtTypingConfig
            {
                rounds = new List<ThoughtTypingRound>
                {
                    new ThoughtTypingRound
                    {
                        title = "쓸데 없는 생각 없애기",
                        warningText = "쓸데 없는 생각 출현!!",
                        instruction = "쓸데 없는 생각을 입력한 뒤 Enter로 없애버리세요!",
                        bubbleText = string.Empty,
                        timeLimitSeconds = 30f,
                        mistakePenaltySeconds = 2f,
                        simultaneousThoughtCount = 16,
                        thoughtLifetimeSeconds = 5.5f,
                        fadeInSeconds = 0.45f,
                        fadeOutSeconds = 0.35f,
                        wordFontSize = 30,
                        successResultKey = "thought_success",
                        failureResultKey = "thought_failure",
                        harmfulThoughts = new List<string>
                        {
                            "민용 생각",
                            "보름달",
                            "너무 빠름",
                            "도망치자",
                            "잠이나 자자",
                            "발표 걱정",
                            "아무 말 말자",
                            "괜히 걱정"
                        },
                        protectedThoughts = new List<string>
                        {
                            "가은과 대화",
                            "가은과 작업",
                            "가은에게 솔직히",
                            "가은이 고마움",
                            "가은과 산책",
                            "가은의 미소",
                            "가은과 게임",
                            "가은에게 연락"
                        }
                    }
                }
            };
        }
    }

    [Serializable]
    public sealed class ThoughtTypingRound
    {
        public string title = "쓸데 없는 생각 없애기";
        public string warningText = "쓸데 없는 생각 출현!!";
        public string instruction = "쓸데 없는 생각을 입력한 뒤 Enter로 없애버리세요!";
        public string bubbleText = string.Empty;
        public float timeLimitSeconds = 30f;
        public float mistakePenaltySeconds = 1.5f;
        public int simultaneousThoughtCount = 16;
        public float thoughtLifetimeSeconds = 5.5f;
        public float fadeInSeconds = 0.55f;
        public float fadeOutSeconds = 0.85f;
        public int wordFontSize = 54;
        public string successResultKey = "thought_success";
        public string failureResultKey = "thought_failure";
        public List<string> thoughts = new List<string>();
        public List<string> harmfulThoughts = new List<string>();
        public List<string> protectedThoughts = new List<string>();

        public List<string> GetHarmfulThoughts()
        {
            var result = GetCleanWords(harmfulThoughts);
            if (result.Count == 0)
            {
                result = GetCleanWords(thoughts);
            }

            return result;
        }

        public List<string> GetProtectedThoughts()
        {
            return GetCleanWords(protectedThoughts);
        }

        private static List<string> GetCleanWords(List<string> words)
        {
            var result = new List<string>();
            var seen = new HashSet<string>();
            if (words == null)
            {
                return result;
            }

            foreach (var word in words)
            {
                if (!string.IsNullOrWhiteSpace(word))
                {
                    var cleanWord = word.Trim();
                    if (seen.Add(cleanWord))
                    {
                        result.Add(cleanWord);
                    }
                }
            }

            return result;
        }
    }

    public static class ThoughtTypingConfigLoader
    {
        private const string ResourcePath = "ThoughtTypingPrototype/ThoughtTypingConfig";

        public static ThoughtTypingConfig Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Thought typing config not found at Resources/{ResourcePath}.json. Using defaults.");
                return ThoughtTypingConfig.CreateDefault();
            }

            try
            {
                var config = JsonUtility.FromJson<ThoughtTypingConfig>(asset.text);
                return config != null ? config : ThoughtTypingConfig.CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to read thought typing config: {exception.Message}. Using defaults.");
                return ThoughtTypingConfig.CreateDefault();
            }
        }
    }
}
