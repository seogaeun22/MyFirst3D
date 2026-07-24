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
        [LabelText("Choice Text / Result Key")]
        [Required]
        public string Key;

        [LabelText("Next Node")]
        [Required]
        public StoryNode Target;
    }

    public sealed class StoryNode : ScriptableObject
    {
        [LabelText("Display Name")]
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
        [LabelText("Start Node")]
        [Required]
        public StoryNode StartNode;

        [LabelText("All Nodes")]
        [ReadOnly]
        [ListDrawerSettings(DefaultExpandedState = true, ShowPaging = false)]
        public List<StoryNode> Nodes = new();

        public List<string> GetValidationErrors()
        {
            var errors = new List<string>();
            var knownNodes = new HashSet<StoryNode>();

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
