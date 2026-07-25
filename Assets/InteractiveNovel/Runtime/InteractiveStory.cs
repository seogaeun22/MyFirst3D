using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Video;

namespace MyFirst3D.InteractiveNovel
{
    public enum StoryNodeType
    {
        Choice = 0,
        MiniGame = 1,
        Ending = 2,
        None = 3
    }

    [Serializable]
    public sealed class StoryTransition
    {
        [LabelText("Choice Text / Result Key")]
        [Required]
        public string Key;

        [LabelText("Next Node")]
        [Required]
        public StoryNode Target;
    }

    public sealed class StoryNode : ScriptableObject
    {
        [HideInInspector]
        public string Id;

        [LabelText("표시 이름")]
        [Required]
        public string DisplayName = "New Node";

        [LabelText("Video Clip")]
        [Required]
        public VideoClip Video;

        [LabelText("After Video Ends")]
        [EnumToggleButtons]
        public StoryNodeType Type;

        [LabelText("Mini Game Prefab")]
        [ShowIf(nameof(UsesMiniGame))]
        [Required]
        public MiniGameBehaviour MiniGamePrefab;

        [LabelText("Transitions")]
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

        [LabelText("All Nodes")]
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
                errors.Add("Start node is not assigned.");
            }

            for (var i = 0; i < Nodes.Count; i++)
            {
                var node = Nodes[i];
                if (node == null)
                {
                    errors.Add($"Node list item {i + 1} is empty.");
                    continue;
                }

                if (!knownNodes.Add(node))
                {
                    errors.Add($"'{node.DisplayName}' is duplicated in the node list.");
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
                errors.Add("Start node is not included in the node list.");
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
                errors.Add($"'{node.name}' has no display name.");
            }

            if (node.Video == null)
            {
                errors.Add($"'{nodeName}' has no video clip.");
            }

            if (node.Type == StoryNodeType.Ending)
            {
                return;
            }

            if (node.Type == StoryNodeType.MiniGame && node.MiniGamePrefab == null)
            {
                errors.Add($"'{nodeName}' has no mini game prefab.");
            }

            if (node.Transitions.Count == 0)
            {
                if (node.Type == StoryNodeType.None)
                {
                    return;
                }

                errors.Add($"'{nodeName}' has no transitions.");
                return;
            }

            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < node.Transitions.Count; i++)
            {
                var transition = node.Transitions[i];
                if (transition == null)
                {
                    errors.Add($"'{nodeName}' transition {i + 1} is empty.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(transition.Key))
                {
                    errors.Add($"'{nodeName}' transition {i + 1} has no key.");
                }
                else if (!keys.Add(transition.Key))
                {
                    errors.Add($"'{nodeName}' has duplicated transition key '{transition.Key}'.");
                }

                if (transition.Target == null)
                {
                    errors.Add($"'{nodeName}' transition '{transition.Key}' has no target node.");
                }
                else if (!knownNodes.Contains(transition.Target))
                {
                    errors.Add($"'{nodeName}' transition '{transition.Key}' points outside this story.");
                }
            }
        }
    }
}
