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
                        title = "산책길 가은 생각 정리",
                        warningText = "\uc7a1\uc0dd\uac01 \ucd9c\ud604!!",
                        instruction = "가은 관련 문장만 그대로 입력한 뒤 Enter로 지우세요. 나머지는 페이크입니다.",
                        bubbleText = "\uadf8\uac8c\u2026\u2026.",
                        timeLimitSeconds = 55f,
                        mistakePenaltySeconds = 2f,
                        maxHealth = 3,
                        simultaneousThoughtCount = 10,
                        thoughtLifetimeSeconds = 5.5f,
                        fadeInSeconds = 0.45f,
                        fadeOutSeconds = 0.35f,
                        wordFontSize = 30,
                        successResultKey = "thought_success",
                        failureResultKey = "thought_failure",
                        harmfulThoughts = new List<string>
                        {
                            "가은과 대화",
                            "가은과 작업",
                            "가은에게 솔직히",
                            "가은이 고마움",
                            "가은과 산책"
                        },
                        protectedThoughts = new List<string>
                        {
                            "민용 생각",
                            "보름달",
                            "너무 빠름",
                            "도망치자",
                            "잠이나 자자",
                            "발표 걱정",
                            "물병",
                            "아무 말 말자"
                        }
                    }
                }
            };
        }
    }

    [Serializable]
    public sealed class ThoughtTypingRound
    {
        public string title = "\uc7a1\uc0dd\uac01 \uc81c\uac70";
        public string warningText = "\uc7a1\uc0dd\uac01 \ucd9c\ud604!!";
        public string instruction = "\ube68\uac04 \uc7a1\uc0dd\uac01\ub9cc \uc785\ub825\ud558\uace0, \ubc1d\uc740 \ub2e8\uc5b4\ub294 \uac74\ub4dc\ub9ac\uc9c0 \ub9c8.";
        public string bubbleText = "\uc9c0\uae08 \uc9d1\uc911\ud574\uc57c \ud558\ub294\ub370...";
        public float timeLimitSeconds = 45f;
        public float mistakePenaltySeconds = 1.5f;
        public int maxHealth = 3;
        public int simultaneousThoughtCount = 22;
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
            if (words == null)
            {
                return result;
            }

            foreach (var word in words)
            {
                if (!string.IsNullOrWhiteSpace(word))
                {
                    result.Add(word.Trim());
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
