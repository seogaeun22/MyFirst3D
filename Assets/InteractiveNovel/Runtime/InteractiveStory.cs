using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Video;

namespace MyFirst3D.InteractiveNovel
{
    public enum StoryNodeType
    {
        Choice,
        MiniGame,
        Ending
    }

    [Serializable]
    public sealed class StoryTransition
    {
        [LabelText("선택 문구 / 결과 키")]
        [Required]
        public string Key;

        [LabelText("다음 노드")]
        [Required]
        public StoryNode Target;
    }

    public sealed class StoryNode : ScriptableObject
    {
        [HideInInspector]
        public string Id;

        [LabelText("표시 이름")]
        [Required]
        public string DisplayName = "새 노드";

        [LabelText("재생 영상")]
        [Required]
        public VideoClip Video;

        [LabelText("영상 종료 후")]
        [EnumToggleButtons]
        public StoryNodeType Type;

        [LabelText("미니게임 프리팹")]
        [ShowIf(nameof(UsesMiniGame))]
        [Required]
        public MiniGameBehaviour MiniGamePrefab;

        [LabelText("분기")]
        [HideIf(nameof(IsEnding))]
        [ListDrawerSettings(DefaultExpandedState = true, ShowPaging = false)]
        public List<StoryTransition> Transitions = new();

        [HideInInspector]
        public Vector2 EditorPosition = new(80f, 80f);

        private bool UsesMiniGame => Type == StoryNodeType.MiniGame;
        private bool IsEnding => Type == StoryNodeType.Ending;

        public StoryTransition FindTransition(string key)
        {
            return Transitions.Find(transition =>
                transition != null &&
                string.Equals(transition.Key, key, StringComparison.Ordinal));
        }
    }

    [CreateAssetMenu(fileName = "InteractiveStory", menuName = "Interactive Novel/Story")]
    public sealed class InteractiveStory : ScriptableObject
    {
        [HideInInspector]
        public string Id;

        [LabelText("시작 노드")]
        [Required]
        public StoryNode StartNode;

        [LabelText("전체 노드")]
        [ReadOnly]
        [ListDrawerSettings(DefaultExpandedState = true, ShowPaging = false)]
        public List<StoryNode> Nodes = new();

        public StoryNode FindNode(string id)
        {
            return Nodes.Find(node =>
                node != null &&
                string.Equals(node.Id, id, StringComparison.Ordinal));
        }

        public List<string> GetValidationErrors()
        {
            var errors = new List<string>();
            var knownNodes = new HashSet<StoryNode>();
            var knownIds = new HashSet<string>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(Id))
            {
                errors.Add("스토리 저장 ID가 없습니다. Story Graph를 한 번 열어주세요.");
            }

            if (StartNode == null)
            {
                errors.Add("시작 노드가 지정되지 않았습니다.");
            }

            for (var i = 0; i < Nodes.Count; i++)
            {
                var node = Nodes[i];
                if (node == null)
                {
                    errors.Add($"전체 노드 목록의 {i + 1}번째 항목이 비어 있습니다.");
                    continue;
                }

                if (!knownNodes.Add(node))
                {
                    errors.Add($"'{node.DisplayName}' 노드가 전체 노드 목록에 중복되어 있습니다.");
                }

                if (string.IsNullOrWhiteSpace(node.Id))
                {
                    errors.Add($"'{node.DisplayName}' 노드의 저장 ID가 없습니다.");
                }
                else if (!knownIds.Add(node.Id))
                {
                    errors.Add($"'{node.DisplayName}' 노드의 저장 ID가 중복되어 있습니다.");
                }
            }

            if (StartNode != null && !knownNodes.Contains(StartNode))
            {
                errors.Add("시작 노드가 전체 노드 목록에 포함되어 있지 않습니다.");
            }

            foreach (var node in knownNodes)
            {
                ValidateNode(node, knownNodes, errors);
            }

            return errors;
        }

        private static void ValidateNode(
            StoryNode node,
            HashSet<StoryNode> knownNodes,
            List<string> errors)
        {
            var nodeName = string.IsNullOrWhiteSpace(node.DisplayName) ? node.name : node.DisplayName;

            if (string.IsNullOrWhiteSpace(node.DisplayName))
            {
                errors.Add($"'{node.name}' 노드의 표시 이름이 비어 있습니다.");
            }

            if (node.Video == null)
            {
                errors.Add($"'{nodeName}' 노드에 영상이 지정되지 않았습니다.");
            }

            if (node.Type == StoryNodeType.Ending)
            {
                return;
            }

            if (node.Type == StoryNodeType.MiniGame && node.MiniGamePrefab == null)
            {
                errors.Add($"'{nodeName}' 노드에 미니게임 프리팹이 지정되지 않았습니다.");
            }

            if (node.Transitions.Count == 0)
            {
                errors.Add($"'{nodeName}' 노드에 분기가 없습니다.");
                return;
            }

            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < node.Transitions.Count; i++)
            {
                var transition = node.Transitions[i];
                if (transition == null)
                {
                    errors.Add($"'{nodeName}' 노드의 {i + 1}번째 분기가 비어 있습니다.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(transition.Key))
                {
                    errors.Add($"'{nodeName}' 노드의 {i + 1}번째 분기 문구/결과 키가 비어 있습니다.");
                }
                else if (!keys.Add(transition.Key))
                {
                    errors.Add($"'{nodeName}' 노드에 '{transition.Key}' 분기가 중복되어 있습니다.");
                }

                if (transition.Target == null)
                {
                    errors.Add($"'{nodeName}' 노드의 '{transition.Key}' 분기에 다음 노드가 없습니다.");
                }
                else if (!knownNodes.Contains(transition.Target))
                {
                    errors.Add(
                        $"'{nodeName}' 노드의 '{transition.Key}' 분기가 전체 노드 목록 밖의 노드를 가리킵니다.");
                }
            }
        }
    }
}
