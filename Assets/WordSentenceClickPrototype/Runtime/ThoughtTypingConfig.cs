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
                        title = "\uc7a1\uc0dd\uac01 \uc81c\uac70",
                        warningText = "\uc7a1\uc0dd\uac01 \ucd9c\ud604!!",
                        instruction = "\ube68\uac04 \uc7a1\uc0dd\uac01\ub9cc \uc785\ub825\ud558\uace0, \ubc1d\uc740 \ub2e8\uc5b4\ub294 \uac74\ub4dc\ub9ac\uc9c0 \ub9c8.",
                        bubbleText = "\uc9c0\uae08 \uc9d1\uc911\ud574\uc57c \ud558\ub294\ub370...",
                        timeLimitSeconds = 45f,
                        mistakePenaltySeconds = 1.5f,
                        maxHealth = 3,
                        simultaneousThoughtCount = 22,
                        thoughtLifetimeSeconds = 5.5f,
                        fadeInSeconds = 0.55f,
                        fadeOutSeconds = 0.85f,
                        wordFontSize = 54,
                        successResultKey = "thought_success",
                        failureResultKey = "thought_failure",
                        harmfulThoughts = new List<string>
                        {
                            "\uc9c8\ud22c",
                            "\ub9dd\uc0c1",
                            "\ubd88\uc548",
                            "\ucd08\uc870",
                            "\ud6c4\ud68c",
                            "\uc7a1\ub150",
                            "\uc758\uc2ec",
                            "\ub3c4\ub9dd"
                        },
                        protectedThoughts = new List<string>
                        {
                            "\ubbfc\uc218",
                            "\ub208\ub9de\ucda4",
                            "\uc2ec\uc7a5\uc18c\ub9ac",
                            "\uc6c3\uc74c",
                            "\uc9c4\uc2ec",
                            "\uc6a9\uae30",
                            "\uc57d\uc18d",
                            "\uc0ac\ub791"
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
