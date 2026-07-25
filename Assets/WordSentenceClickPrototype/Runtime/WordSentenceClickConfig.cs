using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [Serializable]
    public sealed class WordSentenceClickConfig
    {
        public List<WordSentenceClickRound> rounds = new List<WordSentenceClickRound>();

        public WordSentenceClickRound GetRound(int index)
        {
            if (rounds == null || rounds.Count == 0)
            {
                return CreateDefault().rounds[0];
            }

            return rounds[Mathf.Clamp(index, 0, rounds.Count - 1)];
        }

        public static WordSentenceClickConfig CreateDefault()
        {
            return new WordSentenceClickConfig
            {
                rounds = new List<WordSentenceClickRound>
                {
                    new WordSentenceClickRound
                    {
                        title = "디펜스 기획 대답 만들기",
                        instruction = "맞는 단어만 순서대로 고르세요. 틀리면 목숨이 줄어듭니다.",
                        wordSlotCount = 4,
                        wordFontSize = 42,
                        timeLimitSeconds = 60f,
                        darknessEnabled = true,
                        darknessAlpha = 1f,
                        spotlightRadius = 145f,
                        spotlightSoftness = 95f,
                        successResultKey = "success",
                        failureResultKey = "failure",
                        answerSentences = new List<string>
                        {
                            "플레이가 다음 라운드에 남습니다",
                            "선택이 다음 라운드에 남습니다"
                        },
                        fakeWords = new List<string>
                        {
                            "적이",
                            "우리를",
                            "디펜스하면",
                            "저희가",
                            "공격합니다",
                            "단순히",
                            "적을",
                            "막는",
                            "차별점이",
                            "생깁니다",
                            "모르겠습니다"
                        },
                        wordCounts = new List<WordSentenceClickWordCount>()
                    }
                }
            };
        }
    }

    [Serializable]
    public sealed class WordSentenceClickRound
    {
        public string title = "Word Sentence Prototype";
        public string instruction = "Click moving words to build a sentence.";
        public int wordSlotCount = 3;
        public int wordFontSize = 44;
        public float timeLimitSeconds = 60f;
        public bool darknessEnabled = true;
        public float darknessAlpha = 1f;
        public float spotlightRadius = 145f;
        public float spotlightSoftness = 95f;
        public string successResultKey = "success";
        public string failureResultKey = "failure";
        public List<string> answerSentences = new List<string>();
        public List<string> fakeWords = new List<string>();
        public List<WordSentenceClickWordCount> wordCounts = new List<WordSentenceClickWordCount>();

        public List<string> GetAnswers()
        {
            var result = new List<string>();
            if (answerSentences == null)
            {
                return result;
            }

            foreach (var answer in answerSentences)
            {
                var normalized = NormalizeSentence(answer);
                if (!string.IsNullOrWhiteSpace(normalized) && !result.Contains(normalized))
                {
                    result.Add(normalized);
                }
            }

            return result;
        }

        public int GetSlotCount()
        {
            if (wordSlotCount > 0)
            {
                return wordSlotCount;
            }

            var longest = 0;
            foreach (var answer in GetAnswers())
            {
                longest = Mathf.Max(longest, SplitWords(answer).Count);
            }

            return Mathf.Max(1, longest);
        }

        public static string NormalizeSentence(string value)
        {
            return string.Join(" ", SplitWords(value));
        }

        public static List<string> SplitWords(string value)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(value))
            {
                return result;
            }

            var parts = value.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var word = part.Trim();
                if (!string.IsNullOrWhiteSpace(word))
                {
                    result.Add(word);
                }
            }

            return result;
        }
    }

    [Serializable]
    public sealed class WordSentenceClickWordCount
    {
        public string word;
        public int count = 1;
    }

    public static class WordSentenceClickConfigLoader
    {
        private const string ResourcePath = "WordSentenceClickPrototype/WordSentenceClickConfig";

        public static WordSentenceClickConfig Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"Word sentence click config not found at Resources/{ResourcePath}.json. Using defaults.");
                return WordSentenceClickConfig.CreateDefault();
            }

            try
            {
                var config = JsonUtility.FromJson<WordSentenceClickConfig>(asset.text);
                return config != null ? config : WordSentenceClickConfig.CreateDefault();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to read word sentence click config: {exception.Message}. Using defaults.");
                return WordSentenceClickConfig.CreateDefault();
            }
        }
    }
}
