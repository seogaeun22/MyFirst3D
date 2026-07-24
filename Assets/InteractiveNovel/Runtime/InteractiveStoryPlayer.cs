using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MyFirst3D.InteractiveNovel
{
    public sealed class InteractiveStoryPlayer : MonoBehaviour
    {
        [Header("Story")]
        [SerializeField] private InteractiveStory story;
        [SerializeField] private bool playOnStart = true;

        [Header("Video")]
        [SerializeField] private VideoPlayer videoPlayer;

        [Header("Choices")]
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private Transform choiceContainer;
        [SerializeField] private Button choiceButtonTemplate;

        [Header("Mini Game")]
        [SerializeField] private Transform miniGameContainer;

        public StoryNode CurrentNode { get; private set; }
        public event Action<StoryNode> NodeStarted;
        public event Action StoryEnded;

        private readonly List<Button> _choiceButtons = new();
        private MiniGameBehaviour _miniGame;

        private void Awake()
        {
            AssertSetup();

            choiceButtonTemplate.gameObject.SetActive(false);
            choicePanel.SetActive(false);
            videoPlayer.isLooping = false;
            videoPlayer.loopPointReached += HandleVideoEnded;
            videoPlayer.errorReceived += HandleVideoError;
        }

        private void Start()
        {
            if (playOnStart)
            {
                PlayNode(story.StartNode);
            }
        }

        private void OnDestroy()
        {
            videoPlayer.loopPointReached -= HandleVideoEnded;
            videoPlayer.errorReceived -= HandleVideoError;

            if (_miniGame != null)
            {
                _miniGame.Completed -= HandleMiniGameCompleted;
            }
        }

        public void PlayNode(StoryNode node)
        {
            Debug.Assert(node != null, $"{name}: 재생할 스토리 노드가 없습니다.");
            Debug.Assert(story.Nodes.Contains(node), $"{name}: 스토리에 포함되지 않은 노드를 재생하려고 했습니다.");

            if (node == null || !story.Nodes.Contains(node))
            {
                throw new InvalidOperationException($"{name}: 유효하지 않은 스토리 노드입니다.");
            }

            ClearInteraction();
            videoPlayer.Stop();

            CurrentNode = node;
            videoPlayer.clip = node.Video;
            videoPlayer.Play();
            NodeStarted?.Invoke(node);
        }

        private void HandleVideoEnded(VideoPlayer source)
        {
            if (source != videoPlayer || CurrentNode == null)
            {
                return;
            }

            // Stop은 첫 프레임으로 되돌리므로 마지막 프레임을 유지하기 위해 Pause를 사용한다.
            source.Pause();

            switch (CurrentNode.Type)
            {
                case StoryNodeType.Choice:
                    ShowChoices();
                    break;
                case StoryNodeType.MiniGame:
                    StartMiniGame();
                    break;
                case StoryNodeType.Ending:
                    StoryEnded?.Invoke();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void ShowChoices()
        {
            choicePanel.SetActive(true);

            foreach (var transition in CurrentNode.Transitions)
            {
                var button = Instantiate(choiceButtonTemplate, choiceContainer);
                var tmpLabel = button.GetComponentInChildren<TMP_Text>(true);
                var legacyLabel = button.GetComponentInChildren<Text>(true);

                Debug.Assert(
                    tmpLabel != null || legacyLabel != null,
                    $"{choiceButtonTemplate.name}: 선택지 버튼 템플릿에 TMP_Text 또는 Text가 없습니다.");

                if (tmpLabel == null && legacyLabel == null)
                {
                    throw new InvalidOperationException("선택지 버튼 템플릿의 글자 설정이 올바르지 않습니다.");
                }

                button.name = $"Choice - {transition.Key}";
                if (tmpLabel != null)
                {
                    tmpLabel.text = transition.Key;
                }
                else
                {
                    legacyLabel.text = transition.Key;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => PlayNode(transition.Target));
                button.gameObject.SetActive(true);
                _choiceButtons.Add(button);
            }
        }

        private void StartMiniGame()
        {
            _miniGame = Instantiate(CurrentNode.MiniGamePrefab, miniGameContainer);
            _miniGame.Completed += HandleMiniGameCompleted;
            _miniGame.Begin();
        }

        private void HandleMiniGameCompleted(string resultKey)
        {
            var transition = CurrentNode.FindTransition(resultKey);

            Debug.Assert(
                transition != null,
                $"{CurrentNode.DisplayName}: 미니게임 결과 '{resultKey}'에 연결된 분기가 없습니다.");

            if (transition == null)
            {
                throw new InvalidOperationException(
                    $"{CurrentNode.DisplayName}: 알 수 없는 미니게임 결과 '{resultKey}'입니다.");
            }

            PlayNode(transition.Target);
        }

        private void ClearInteraction()
        {
            choicePanel.SetActive(false);

            foreach (var button in _choiceButtons)
            {
                Destroy(button.gameObject);
            }

            _choiceButtons.Clear();

            if (_miniGame == null)
            {
                return;
            }

            _miniGame.Completed -= HandleMiniGameCompleted;
            Destroy(_miniGame.gameObject);
            _miniGame = null;
        }

        private void AssertSetup()
        {
            Debug.Assert(story != null, $"{name}: InteractiveStory가 지정되지 않았습니다.");
            Debug.Assert(videoPlayer != null, $"{name}: VideoPlayer가 지정되지 않았습니다.");
            Debug.Assert(choicePanel != null, $"{name}: 선택지 패널이 지정되지 않았습니다.");
            Debug.Assert(choiceContainer != null, $"{name}: 선택지 컨테이너가 지정되지 않았습니다.");
            Debug.Assert(choiceButtonTemplate != null, $"{name}: 선택지 버튼 템플릿이 지정되지 않았습니다.");
            Debug.Assert(miniGameContainer != null, $"{name}: 미니게임 컨테이너가 지정되지 않았습니다.");

            if (story == null ||
                videoPlayer == null ||
                choicePanel == null ||
                choiceContainer == null ||
                choiceButtonTemplate == null ||
                miniGameContainer == null)
            {
                throw new InvalidOperationException($"{name}: InteractiveStoryPlayer 설정을 확인하세요.");
            }

            var errors = story.GetValidationErrors();
            Debug.Assert(errors.Count == 0, $"{story.name}:\n{string.Join("\n", errors)}");

            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"{story.name}:\n{string.Join("\n", errors)}");
            }
        }

        private void HandleVideoError(VideoPlayer source, string message)
        {
            Debug.LogError(
                $"{name}: '{CurrentNode?.DisplayName}' 영상 재생 실패 - {message}",
                source);
        }
    }
}
