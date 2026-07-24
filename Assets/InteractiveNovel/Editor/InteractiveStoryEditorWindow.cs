using System;
using System.Linq;
using MyFirst3D.InteractiveNovel;
using UnityEditor;
using UnityEngine;

namespace MyFirst3D.InteractiveNovel.Editor
{
    public sealed class InteractiveStoryEditorWindow : EditorWindow
    {
        [SerializeField] private InteractiveStory story;

        private Vector2 _scroll;

        [MenuItem("Tools/Interactive Novel/Story Graph")]
        private static void Open()
        {
            GetWindow<InteractiveStoryEditorWindow>("Story Graph").Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Interactive Story", EditorStyles.boldLabel);
            story = (InteractiveStory)EditorGUILayout.ObjectField(
                "Story",
                story,
                typeof(InteractiveStory),
                false);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Create Story"))
                {
                    CreateStory();
                }

        public void CreateGUI()
        {
            rootVisualElement.style.flexDirection = FlexDirection.Column;
            rootVisualElement.Add(CreateToolbar());

            var content = new VisualElement();
            content.style.flexDirection = FlexDirection.Row;
            content.style.flexGrow = 1f;
            rootVisualElement.Add(content);

            _graphView = new StoryGraphView(SelectNode, GraphDataChanged);
            _graphView.style.flexGrow = 1f;
            content.Add(_graphView);

            var inspectorPanel = new VisualElement();
            inspectorPanel.style.width = 360f;
            inspectorPanel.style.minWidth = 280f;
            inspectorPanel.style.borderLeftWidth = 1f;
            inspectorPanel.style.borderLeftColor = new Color(0.12f, 0.12f, 0.12f);
            content.Add(inspectorPanel);

            var inspectorTitle = new Label("Odin Inspector");
            inspectorTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            inspectorTitle.style.paddingLeft = 8f;
            inspectorTitle.style.paddingTop = 6f;
            inspectorTitle.style.paddingBottom = 6f;
            inspectorPanel.Add(inspectorTitle);

            _inspector = new IMGUIContainer(DrawInspector);
            _inspector.style.flexGrow = 1f;
            inspectorPanel.Add(_inspector);

            _storyField.SetValueWithoutNotify(story);
            EnsureIds();
            Inspect(story);
            ReloadGraph(true);
        }

                    if (GUILayout.Button("Validate"))
                    {
                        ValidateStory();
                    }
                }
            }

            if (story == null)
            {
                EditorGUILayout.HelpBox(
                    "Create or select an InteractiveStory asset to edit nodes.",
                    MessageType.Info);
                return;
            }

            DrawStory();
        }

        private void DrawStory()
        {
            Undo.RecordObject(story, "Edit Story");

            story.StartNode = (StoryNode)EditorGUILayout.ObjectField(
                "Start Node",
                story.StartNode,
                typeof(StoryNode),
                false);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Nodes", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (var i = 0; i < story.Nodes.Count; i++)
            {
                var node = story.Nodes[i];
                if (node == null)
                {
                    DrawMissingNode(i);
                    continue;
                }

                DrawNode(i, node);
            }

            EditorGUILayout.EndScrollView();

            if (GUI.changed)
            {
                EditorUtility.SetDirty(story);
            }
        }

        private void DrawMissingNode(int index)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"Missing Node {index + 1}", EditorStyles.boldLabel);
                if (GUILayout.Button("Remove Missing Entry"))
                {
                    Undo.RecordObject(story, "Remove Missing Node");
                    story.Nodes.RemoveAt(index);
                    EditorUtility.SetDirty(story);
                }
            }
        }

        private void DrawNode(int index, StoryNode node)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(
                        $"{index + 1}. {(string.IsNullOrWhiteSpace(node.DisplayName) ? node.name : node.DisplayName)}",
                        EditorStyles.boldLabel);

                    if (GUILayout.Button("Set Start", GUILayout.Width(80f)))
                    {
                        Undo.RecordObject(story, "Set Start Node");
                        story.StartNode = node;
                        EditorUtility.SetDirty(story);
                    }

                    if (GUILayout.Button("Delete", GUILayout.Width(60f)) &&
                        EditorUtility.DisplayDialog(
                            "Delete Node",
                            $"Delete '{node.name}' and clear transitions that point to it?",
                            "Delete",
                            "Cancel"))
                    {
                        DeleteNode(node);
                        return;
                    }
                }

                Undo.RecordObject(node, "Edit Story Node");
                node.DisplayName = EditorGUILayout.TextField("Display Name", node.DisplayName);
                node.Video = (UnityEngine.Video.VideoClip)EditorGUILayout.ObjectField(
                    "Video",
                    node.Video,
                    typeof(UnityEngine.Video.VideoClip),
                    false);
                node.Type = (StoryNodeType)EditorGUILayout.EnumPopup("Type", node.Type);

        private void SetStory(InteractiveStory value)
        {
            story = value;
            _selectedNode = null;
            _storyField?.SetValueWithoutNotify(story);
            Inspect(story);
            ReloadGraph(true);
            UpdateToolbar();
        }

                if (node.Type != StoryNodeType.Ending)
                {
                    DrawTransitions(node);
                }

                if (GUI.changed)
                {
                    EditorUtility.SetDirty(node);
                }
            }
        }

        private void DrawTransitions(StoryNode node)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Transitions", EditorStyles.miniBoldLabel);

            for (var i = 0; i < node.Transitions.Count; i++)
            {
                var transition = node.Transitions[i];
                if (transition == null)
                {
                    transition = new StoryTransition();
                    node.Transitions[i] = transition;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    transition.Key = EditorGUILayout.TextField(transition.Key, GUILayout.MinWidth(100f));
                    transition.Target = (StoryNode)EditorGUILayout.ObjectField(
                        transition.Target,
                        typeof(StoryNode),
                        false);

                    if (GUILayout.Button("-", GUILayout.Width(24f)))
                    {
                        Undo.RecordObject(node, "Remove Transition");
                        node.Transitions.RemoveAt(i);
                        EditorUtility.SetDirty(node);
                        i--;
                    }
                }
            }

            if (GUILayout.Button("+ Transition"))
            {
                Undo.RecordObject(node, "Add Transition");
                node.Transitions.Add(new StoryTransition { Key = "success" });
                EditorUtility.SetDirty(node);
            }
        }

        private void CreateStory()
        {
            var path = EditorUtility.SaveFilePanelInProject(
                "Create Interactive Story",
                "InteractiveStory",
                "asset",
                "Choose where to save the story asset.");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var newStory = CreateInstance<InteractiveStory>();
            newStory.Id = NewId();
            AssetDatabase.CreateAsset(newStory, path);
            story = newStory;
            CreateNode("Start");
            AssetDatabase.SaveAssets();
        }

        private void CreateNode(string displayName = "New Node")
        {
            if (story == null)
            {
                return;
            }

            var storyPath = AssetDatabase.GetAssetPath(story);
            if (string.IsNullOrEmpty(storyPath))
            {
                EditorUtility.DisplayDialog("Story Graph", "Save the story asset first.", "OK");
                return;
            }

            var node = CreateInstance<StoryNode>();
            node.Id = NewId();
            var existingNames = story.Nodes
                .Where(item => item != null)
                .Select(item => item.name)
                .ToArray();

            node.name = ObjectNames.GetUniqueName(existingNames, displayName);
            node.DisplayName = node.name;
            node.EditorPosition = new Vector2(
                80f + story.Nodes.Count % 4 * 300f,
                80f + story.Nodes.Count / 4 * 220f);

            Undo.RegisterCreatedObjectUndo(node, "Create Story Node");
            AssetDatabase.AddObjectToAsset(node, story);
            Undo.RecordObject(story, "Add Story Node");
            story.Nodes.Add(node);

            if (story.StartNode == null)
            {
                story.StartNode = node;
            }

            EditorUtility.SetDirty(story);
            EditorUtility.SetDirty(node);
            AssetDatabase.SaveAssets();
        }

        private void DeleteNode(StoryNode node)
        {
            Undo.RecordObject(story, "Delete Story Node");
            foreach (var item in story.Nodes)
            {
                if (item == null || item == node)
                {
                    continue;
                }

                Undo.RecordObject(item, "Disconnect Story Node");
                foreach (var transition in item.Transitions)
                {
                    if (transition?.Target == node)
                    {
                        transition.Target = null;
                    }
                }

                EditorUtility.SetDirty(item);
            }

            story.Nodes.Remove(node);
            if (story.StartNode == node)
            {
                story.StartNode = story.Nodes.FirstOrDefault(item => item != null);
            }

            Undo.DestroyObjectImmediate(node);
            EditorUtility.SetDirty(story);
            AssetDatabase.SaveAssets();
        }

        private void ValidateStory()
        {
            if (story == null)
            {
                return;
            }

            var errors = story.GetValidationErrors();
            if (errors.Count == 0)
            {
                EditorUtility.DisplayDialog("Story Graph", "Validation passed.", "OK");
                return;
            }

            foreach (var error in errors)
            {
                Debug.LogError($"{story.name}: {error}", story);
            }

            EditorUtility.DisplayDialog(
                "Story Graph",
                $"{errors.Count} validation issue(s). Check the Console.",
                "OK");
        }

        private void UpdateToolbar()
        {
            if (_deleteButton == null || _startButton == null)
            {
                return;
            }

            _deleteButton.SetEnabled(story != null && _selectedNode != null);
            _startButton.SetEnabled(
                story != null &&
                _selectedNode != null &&
                story.StartNode != _selectedNode);

            if (rootVisualElement.Q<Toolbar>()?.userData is Button[] storyButtons)
            {
                foreach (var button in storyButtons)
                {
                    button.SetEnabled(story != null);
                }
            }
        }

        private int CalculateFingerprint()
        {
            if (story == null)
            {
                return 0;
            }

            unchecked
            {
                var hash = story.GetInstanceID();
                hash = hash * 31 + (story.StartNode == null ? 0 : story.StartNode.GetInstanceID());

                foreach (var node in story.Nodes)
                {
                    if (node == null)
                    {
                        hash *= 31;
                        continue;
                    }

                    hash = hash * 31 + node.GetInstanceID();
                    hash = hash * 31 + (node.DisplayName?.GetHashCode() ?? 0);
                    hash = hash * 31 + (int)node.Type;
                    hash = hash * 31 + (node.Video == null ? 0 : node.Video.GetInstanceID());

                    foreach (var transition in node.Transitions)
                    {
                        hash = hash * 31 + (transition?.Key?.GetHashCode() ?? 0);
                        hash = hash * 31 +
                               (transition?.Target == null ? 0 : transition.Target.GetInstanceID());
                    }
                }

                return hash;
            }
        }

        private static string NodeName(StoryNode node)
        {
            return string.IsNullOrWhiteSpace(node.DisplayName) ? node.name : node.DisplayName;
        }

        [MenuItem("Tools/Interactive Novel/Run Framework Self Check", priority = 100)]
        public static void RunSelfCheck()
        {
            var testStory = CreateInstance<InteractiveStory>();
            var node = CreateInstance<StoryNode>();
            var transition = new StoryTransition { Key = "win" };

            try
            {
                testStory.Id = "story";
                node.Id = "node";
                testStory.StartNode = node;
                testStory.Nodes.Add(node);
                node.Transitions.Add(transition);

                if (node.FindTransition("win") != transition ||
                    !testStory.GetValidationErrors().Any(error => error.Contains("다음 노드가 없습니다")))
                {
                    throw new InvalidOperationException("Interactive Novel framework self-check failed.");
                }

                Debug.Log("Interactive Novel framework self-check passed.");
            }
            finally
            {
                DestroyImmediate(node);
                DestroyImmediate(testStory);
            }
        }
    }
}
