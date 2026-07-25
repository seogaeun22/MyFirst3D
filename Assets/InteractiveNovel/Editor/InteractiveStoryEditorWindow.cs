using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyFirst3D.InteractiveNovel;
using MyFirst3D.WordSentenceClickPrototype;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace MyFirst3D.InteractiveNovel.Editor
{
    public sealed class InteractiveStoryEditorWindow : EditorWindow
    {
        [SerializeField] private InteractiveStory story;

        private StoryGraphView _graphView;
        private ObjectField _storyField;
        private Button _deleteButton;
        private Button _startButton;
        private IMGUIContainer _inspector;
        private PropertyTree _propertyTree;
        private UnityEngine.Object _inspectedObject;
        private StoryNode _selectedNode;
        private Vector2 _inspectorScroll;
        private int _fingerprint;

        private const string RuntimeRouteJsonPath = "Assets/WordSentenceClickPrototype/Resources/WordSentenceClickPrototype/VisualNovelRouteScenario.json";
        private const string GeneratedRouteStoryPath = "Assets/InteractiveNovel/GeneratedJamRouteStory.asset";
        private const string RouteVideoFolderPath = "Assets/video";
        private const float ImportedRouteXScale = 0.55f;
        private const float ImportedRouteYScale = 0.9f;

        [MenuItem("Tools/Interactive Novel/Story Graph")]
        private static void Open()
        {
            GetWindow<InteractiveStoryEditorWindow>("Story Graph").Show();
        }

        [MenuItem("Tools/Interactive Novel/Import Current Jam Route")]
        private static void ImportRuntimeRouteScenarioMenu()
        {
            var window = GetWindow<InteractiveStoryEditorWindow>("Story Graph");
            window.Show();
            window.ImportRuntimeRouteScenario();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += HandleUndoRedo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= HandleUndoRedo;
            ClearInspector();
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

        private VisualElement CreateToolbar()
        {
            var toolbar = new Toolbar();

            _storyField = new ObjectField
            {
                objectType = typeof(InteractiveStory),
                allowSceneObjects = false
            };
            _storyField.style.width = 260f;
            _storyField.RegisterValueChangedCallback(change =>
                SetStory(change.newValue as InteractiveStory));
            toolbar.Add(_storyField);

            toolbar.Add(new ToolbarButton(CreateStory) { text = "새 스토리" });

            toolbar.Add(new ToolbarButton(ImportRuntimeRouteScenario) { text = "현재 루트 가져오기" });

            var addButton = new ToolbarButton(() => CreateNode()) { text = "+ 노드" };
            addButton.SetEnabled(story != null);
            toolbar.Add(addButton);

            _deleteButton = new ToolbarButton(DeleteSelectedNode) { text = "- 노드" };
            toolbar.Add(_deleteButton);

            _startButton = new ToolbarButton(SetSelectedAsStart) { text = "시작 지정" };
            toolbar.Add(_startButton);

            var validateButton = new ToolbarButton(ValidateStory) { text = "검증" };
            validateButton.SetEnabled(story != null);
            toolbar.Add(validateButton);

            var saveButton = new ToolbarButton(SaveStoryAssets) { text = "저장" };
            saveButton.SetEnabled(story != null);
            toolbar.Add(saveButton);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            toolbar.Add(spacer);

            toolbar.Add(new ToolbarButton(() => _graphView?.FrameAll()) { text = "전체 보기" });
            toolbar.userData = new[] { addButton, validateButton, saveButton };

            UpdateToolbar();
            return toolbar;
        }

        private void OnInspectorUpdate()
        {
            if (story == null || _graphView == null)
            {
                return;
            }

            var current = CalculateFingerprint();
            if (current == _fingerprint)
            {
                return;
            }

            ReloadGraph();
            Repaint();
        }

        private void DrawInspector()
        {
            if (_propertyTree != null && _inspectedObject == null)
            {
                Inspect(story);
            }

            if (_propertyTree == null)
            {
                EditorGUILayout.HelpBox(
                    "Story 에셋 또는 노드를 선택하세요.",
                    MessageType.Info);
                return;
            }

            _inspectorScroll = EditorGUILayout.BeginScrollView(_inspectorScroll);
            var changed = false;
            var changeCheckStarted = false;
            try
            {
                EditorGUI.BeginChangeCheck();
                changeCheckStarted = true;
                _propertyTree.Draw(false);
                changed = EditorGUI.EndChangeCheck();
                changeCheckStarted = false;
            }
            catch (Exception exception) when (IsDestroyedSerializedObjectException(exception))
            {
                if (changeCheckStarted)
                {
                    EditorGUI.EndChangeCheck();
                }

                Inspect(story);
                Repaint();
                return;
            }
            finally
            {
                EditorGUILayout.EndScrollView();
            }

            if (!changed || _inspectedObject == null)
            {
                return;
            }

            EditorUtility.SetDirty(_inspectedObject);
            _fingerprint = 0;
        }

        private void SetStory(InteractiveStory value)
        {
            story = value;
            _selectedNode = null;
            EnsureIds();
            _storyField?.SetValueWithoutNotify(story);
            Inspect(story);
            ReloadGraph(true);
            UpdateToolbar();
        }

        private void SelectNode(StoryNode node)
        {
            _selectedNode = node;
            Inspect(node == null ? story : node);
            UpdateToolbar();
        }

        private void Inspect(UnityEngine.Object target)
        {
            if (_inspectedObject == target && target != null)
            {
                return;
            }

            _propertyTree?.Dispose();
            _propertyTree = null;
            _inspectedObject = target;
            _inspectorScroll = Vector2.zero;

            if (target != null)
            {
                _propertyTree = PropertyTree.Create(target);
            }

            _inspector?.MarkDirtyRepaint();
        }

        private void ClearInspector()
        {
            _propertyTree?.Dispose();
            _propertyTree = null;
            _inspectedObject = null;
            _inspectorScroll = Vector2.zero;
        }

        private static bool IsDestroyedSerializedObjectException(Exception exception)
        {
            if (exception is MissingReferenceException)
            {
                return true;
            }

            return exception.Message?.IndexOf("SerializedObject target has been destroyed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   exception.Message?.IndexOf("has been destroyed", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ReloadGraph(bool frameAll = false)
        {
            if (_graphView == null)
            {
                return;
            }

            _graphView.Populate(story, _selectedNode);
            _fingerprint = CalculateFingerprint();

            if (frameAll && story != null)
            {
                _graphView.schedule.Execute(() => _graphView.FrameAll()).ExecuteLater(50);
            }
        }

        private void GraphDataChanged()
        {
            _fingerprint = CalculateFingerprint();
        }

        private void HandleUndoRedo()
        {
            ReloadGraph();
            Inspect(_selectedNode == null ? story : _selectedNode);
        }

        private void CreateStory()
        {
            var path = EditorUtility.SaveFilePanelInProject(
                "새 인터랙티브 스토리",
                "InteractiveStory",
                "asset",
                "스토리 에셋을 저장할 위치를 선택하세요.");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var newStory = CreateInstance<InteractiveStory>();
            newStory.Id = NewId();
            AssetDatabase.CreateAsset(newStory, path);
            SetStory(newStory);
            CreateNode("시작");
        }

        private void CreateNode(string displayName = "새 노드")
        {
            if (story == null)
            {
                return;
            }

            var path = AssetDatabase.GetAssetPath(story);
            if (string.IsNullOrEmpty(path))
            {
                EditorUtility.DisplayDialog("Story Graph", "먼저 Story 에셋을 저장하세요.", "확인");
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

            var index = story.Nodes.Count;
            node.EditorPosition = new Vector2(
                80f + index % 4 * 300f,
                80f + index / 4 * 220f);

            Undo.RegisterCreatedObjectUndo(node, "Create Story Node");
            AssetDatabase.AddObjectToAsset(node, story);
            Undo.RecordObject(story, "Add Story Node");
            story.Nodes.Add(node);
            if (story.StartNode == null)
            {
                story.StartNode = node;
            }

            EditorUtility.SetDirty(story);

            _selectedNode = node;
            Inspect(node);
            ReloadGraph();
            _graphView.SelectNode(node);
            UpdateToolbar();
        }

        private void DeleteSelectedNode()
        {
            var node = _selectedNode;
            if (story == null ||
                node == null ||
                !EditorUtility.DisplayDialog(
                    "노드 삭제",
                    $"'{NodeName(node)}' 노드와 이 노드를 향한 연결을 삭제합니다.",
                    "삭제",
                    "취소"))
            {
                return;
            }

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

            _selectedNode = null;
            Inspect(story);
            Undo.DestroyObjectImmediate(node);
            EditorUtility.SetDirty(story);

            ReloadGraph();
            UpdateToolbar();
        }

        private void SetSelectedAsStart()
        {
            if (story == null || _selectedNode == null)
            {
                return;
            }

            Undo.RecordObject(story, "Set Start Story Node");
            story.StartNode = _selectedNode;
            EditorUtility.SetDirty(story);
            ReloadGraph();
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
                EditorUtility.DisplayDialog("Story Graph", "검증을 통과했습니다.", "확인");
                return;
            }

            foreach (var error in errors)
            {
                Debug.LogError($"{story.name}: {error}", story);
            }

            EditorUtility.DisplayDialog(
                "Story Graph",
                $"{errors.Count}개의 설정 오류가 있습니다. Console을 확인하세요.",
                "확인");
        }

        private void SaveStoryAssets()
        {
            if (story == null)
            {
                return;
            }

            EditorUtility.SetDirty(story);
            foreach (var node in story.Nodes.Where(item => item != null))
            {
                EditorUtility.SetDirty(node);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private void ImportRuntimeRouteScenario()
        {
            if (!File.Exists(RuntimeRouteJsonPath))
            {
                EditorUtility.DisplayDialog(
                    "Story Graph",
                    $"루트 파일을 찾을 수 없습니다.\n{RuntimeRouteJsonPath}",
                    "확인");
                return;
            }

            var json = File.ReadAllText(RuntimeRouteJsonPath);
            var scenario = JsonUtility.FromJson<VisualNovelRouteScenarioConfig>(json);
            if (scenario?.scenes == null || scenario.scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("Story Graph", "가져올 루트 장면이 없습니다.", "확인");
                return;
            }

            var routeStory = GetOrCreateGeneratedRouteStory();
            _selectedNode = null;
            Inspect(routeStory);
            _graphView?.ClearSelection();
            ClearGeneratedRouteStory(routeStory);
            routeStory.Id = string.IsNullOrWhiteSpace(scenario.startSceneId)
                ? "jam_route"
                : scenario.startSceneId.Trim();

            var nodeBySceneId = new Dictionary<string, StoryNode>(StringComparer.Ordinal);
            foreach (var scene in scenario.scenes)
            {
                if (scene == null || string.IsNullOrWhiteSpace(scene.id))
                {
                    continue;
                }

                var node = CreateRouteNode(routeStory, scene);
                nodeBySceneId[scene.id] = node;
                routeStory.Nodes.Add(node);
            }

            routeStory.StartNode = !string.IsNullOrWhiteSpace(scenario.startSceneId) &&
                                   nodeBySceneId.TryGetValue(scenario.startSceneId, out var startNode)
                ? startNode
                : routeStory.Nodes.FirstOrDefault(item => item != null);

            foreach (var scene in scenario.scenes)
            {
                if (scene == null ||
                    string.IsNullOrWhiteSpace(scene.id) ||
                    !nodeBySceneId.TryGetValue(scene.id, out var source))
                {
                    continue;
                }

                AddRouteChoiceTransitions(nodeBySceneId, source, scene);
                AddRouteMiniGameTransitions(
                    nodeBySceneId,
                    source,
                    HasRouteMiniGame(scene) ? scene.miniGame : null);
                EditorUtility.SetDirty(source);
            }

            EditorUtility.SetDirty(routeStory);

            SetStory(routeStory);
            Selection.activeObject = routeStory;
            EditorUtility.DisplayDialog(
                "Story Graph",
                $"현재 미연시 루트를 에디터 스토리로 가져왔습니다.\n노드 {routeStory.Nodes.Count}개",
                "확인");
        }

        private static InteractiveStory GetOrCreateGeneratedRouteStory()
        {
            var existing = AssetDatabase.LoadAssetAtPath<InteractiveStory>(GeneratedRouteStoryPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureAssetFolder(GeneratedRouteStoryPath);
            var created = CreateInstance<InteractiveStory>();
            created.name = Path.GetFileNameWithoutExtension(GeneratedRouteStoryPath);
            AssetDatabase.CreateAsset(created, GeneratedRouteStoryPath);
            return created;
        }

        private static void EnsureAssetFolder(string assetPath)
        {
            var folderPath = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folderPath) || AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            var parts = folderPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void ClearGeneratedRouteStory(InteractiveStory routeStory)
        {
            var path = AssetDatabase.GetAssetPath(routeStory);
            foreach (var node in AssetDatabase.LoadAllAssetsAtPath(path).OfType<StoryNode>().ToArray())
            {
                DestroyImmediate(node, true);
            }

            routeStory.Nodes.Clear();
            routeStory.StartNode = null;
        }

        private static StoryNode CreateRouteNode(InteractiveStory routeStory, VisualNovelRouteScene scene)
        {
            var node = CreateInstance<StoryNode>();
            node.Id = scene.id.Trim();
            node.name = MakeRouteNodeAssetName(scene);
            node.DisplayName = MakeRouteNodeDisplayName(scene);
            node.Type = IsRouteEnding(scene)
                ? StoryNodeType.Ending
                : IsRouteNone(scene) || IsAutoNoneScene(scene)
                    ? StoryNodeType.None
                    : StoryNodeType.Choice;
            node.EditorPosition = new Vector2(
                scene.flowX * ImportedRouteXScale,
                scene.flowY * ImportedRouteYScale);
            node.Video = ResolveRouteVideoClip(scene);

            AssetDatabase.AddObjectToAsset(node, routeStory);
            EditorUtility.SetDirty(node);
            return node;
        }

        private static VideoClip ResolveRouteVideoClip(VisualNovelRouteScene scene)
        {
            if (scene == null || string.IsNullOrWhiteSpace(scene.video))
            {
                return null;
            }

            var fileName = scene.video.Trim();
            if (!fileName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".mp4";
            }

            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>($"{RouteVideoFolderPath}/{fileName}");
            if (clip != null)
            {
                return clip;
            }

            var stem = Path.GetFileNameWithoutExtension(fileName);
            if (!stem.EndsWith("_자막", StringComparison.Ordinal))
            {
                clip = AssetDatabase.LoadAssetAtPath<VideoClip>($"{RouteVideoFolderPath}/{stem}_자막.mp4");
                if (clip != null)
                {
                    return clip;
                }
            }

            Debug.LogWarning($"Route video was not found: {scene.video}");
            return null;
        }

        private static void AddRouteChoiceTransitions(
            IReadOnlyDictionary<string, StoryNode> nodeBySceneId,
            StoryNode source,
            VisualNovelRouteScene scene)
        {
            if (HasNoOutputs(source.Type) || scene.choices == null)
            {
                return;
            }

            for (var i = 0; i < scene.choices.Length; i++)
            {
                var choice = scene.choices[i];
                if (choice == null)
                {
                    continue;
                }

                var label = string.IsNullOrWhiteSpace(choice.label)
                    ? "선택"
                    : choice.label.Trim();
                AddRouteTransition(nodeBySceneId, source, label, choice.targetId);

                if (!string.IsNullOrWhiteSpace(choice.fallbackTargetId))
                {
                    AddRouteTransition(nodeBySceneId, source, label + " (조건 실패)", choice.fallbackTargetId);
                }

                if (!string.IsNullOrWhiteSpace(choice.zeroGaeunAffectionTargetId))
                {
                    AddRouteTransition(
                        nodeBySceneId,
                        source,
                        label + " (호감도 최저)",
                        choice.zeroGaeunAffectionTargetId);
                }
            }
        }

        private static void AddRouteMiniGameTransitions(
            IReadOnlyDictionary<string, StoryNode> nodeBySceneId,
            StoryNode source,
            VisualNovelRouteMiniGame miniGame)
        {
            if (HasNoOutputs(source.Type) || miniGame == null)
            {
                return;
            }

            AddRouteTransition(nodeBySceneId, source, "성공", miniGame.successTargetId);
            AddRouteTransition(nodeBySceneId, source, "실패", miniGame.failureTargetId);

            if (miniGame.resultTargets == null)
            {
                return;
            }

            for (var i = 0; i < miniGame.resultTargets.Length; i++)
            {
                var resultTarget = miniGame.resultTargets[i];
                if (resultTarget == null || string.IsNullOrWhiteSpace(resultTarget.resultKey))
                {
                    continue;
                }

                AddRouteTransition(nodeBySceneId, source, resultTarget.resultKey.Trim(), resultTarget.targetId);
            }
        }

        private static void AddRouteTransition(
            IReadOnlyDictionary<string, StoryNode> nodeBySceneId,
            StoryNode source,
            string key,
            string targetId)
        {
            if (source == null ||
                string.IsNullOrWhiteSpace(targetId) ||
                !nodeBySceneId.TryGetValue(targetId, out var target))
            {
                return;
            }

            source.Transitions.Add(new StoryTransition
            {
                Key = string.IsNullOrWhiteSpace(key) ? "분기" : key,
                Target = target
            });
        }

        private static bool IsRouteEnding(VisualNovelRouteScene scene)
        {
            return string.Equals(scene.kind, "ending", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(scene.kind, "badEnding", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRouteNone(VisualNovelRouteScene scene)
        {
            return string.Equals(scene.kind, "none", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasRouteMiniGame(VisualNovelRouteScene scene)
        {
            return scene?.miniGame != null &&
                   !string.IsNullOrWhiteSpace(scene.miniGame.kind);
        }

        private static bool IsAutoNoneScene(VisualNovelRouteScene scene)
        {
            if (scene == null ||
                HasRouteMiniGame(scene) ||
                IsRouteEnding(scene) ||
                scene.choices == null ||
                scene.choices.Length != 1)
            {
                return false;
            }

            var choice = scene.choices[0];
            if (choice == null ||
                string.IsNullOrWhiteSpace(choice.targetId) ||
                !string.IsNullOrWhiteSpace(choice.fallbackTargetId) ||
                choice.affectionDelta != 0 ||
                choice.gaeunAffectionDelta != 0 ||
                choice.minyongAffectionDelta != 0 ||
                choice.minAffection != 0 ||
                choice.minGaeunAffection != 0 ||
                choice.minMinyongAffection != 0)
            {
                return false;
            }

            var label = choice.label ?? string.Empty;
            return label.Contains("챕터", StringComparison.Ordinal) ||
                   label.Contains("다음", StringComparison.Ordinal) ||
                   label.EndsWith("로", StringComparison.Ordinal) ||
                   label.EndsWith("으로", StringComparison.Ordinal);
        }

        private static bool HasNoOutputs(StoryNodeType type)
        {
            return type == StoryNodeType.Ending;
        }

        private static string MakeRouteNodeDisplayName(VisualNovelRouteScene scene)
        {
            var title = string.IsNullOrWhiteSpace(scene.title) ? scene.id : scene.title.Trim();
            return string.IsNullOrWhiteSpace(scene.chapter)
                ? title
                : scene.chapter.Trim() + " / " + title;
        }

        private static string MakeRouteNodeAssetName(VisualNovelRouteScene scene)
        {
            var raw = string.IsNullOrWhiteSpace(scene.id) ? "route_node" : scene.id.Trim();
            return raw
                .Replace('/', '_')
                .Replace('\\', '_')
                .Replace(':', '_')
                .Replace('*', '_')
                .Replace('?', '_')
                .Replace('"', '_')
                .Replace('<', '_')
                .Replace('>', '_')
                .Replace('|', '_');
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
                hash = hash * 31 + (story.Id?.GetHashCode() ?? 0);
                hash = hash * 31 + (story.StartNode == null ? 0 : story.StartNode.GetInstanceID());

                foreach (var node in story.Nodes)
                {
                    if (node == null)
                    {
                        hash *= 31;
                        continue;
                    }

                    hash = hash * 31 + node.GetInstanceID();
                    hash = hash * 31 + (node.Id?.GetHashCode() ?? 0);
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

        private void EnsureIds()
        {
            if (story == null)
            {
                return;
            }

            var changed = false;
            if (string.IsNullOrWhiteSpace(story.Id))
            {
                story.Id = NewId();
                changed = true;
            }

            var nodeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in story.Nodes.Where(item => item != null))
            {
                if (!string.IsNullOrWhiteSpace(node.Id) && nodeIds.Add(node.Id))
                {
                    continue;
                }

                node.Id = NewId();
                nodeIds.Add(node.Id);
                EditorUtility.SetDirty(node);
                changed = true;
            }

            if (!changed)
            {
                return;
            }

            EditorUtility.SetDirty(story);
        }

        private static string NewId()
        {
            return Guid.NewGuid().ToString("N");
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
                    testStory.FindNode("node") != node ||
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

    internal sealed class StoryGraphView : GraphView
    {
        private readonly Action<StoryNode> _selectionChanged;
        private readonly Action _dataChanged;
        private readonly Dictionary<StoryNode, StoryGraphNode> _nodes = new();

        private InteractiveStory _story;
        private bool _loading;

        public StoryGraphView(Action<StoryNode> selectionChanged, Action dataChanged)
        {
            _selectionChanged = selectionChanged;
            _dataChanged = dataChanged;

            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            var grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();

            var miniMap = new MiniMap { anchored = true };
            miniMap.SetPosition(new Rect(12f, 32f, 200f, 140f));
            Add(miniMap);

            graphViewChanged = HandleGraphViewChanged;
        }

        public void Populate(InteractiveStory story, StoryNode selectedNode)
        {
            _loading = true;
            _story = story;

            DeleteElements(
                edges.ToList<GraphElement>()
                    .Concat(nodes.ToList<GraphElement>())
                    .ToList());
            _nodes.Clear();

            if (story != null)
            {
                foreach (var node in story.Nodes.Where(item => item != null))
                {
                    var graphNode = new StoryGraphNode(story, node);
                    _nodes.Add(node, graphNode);
                    AddElement(graphNode);
                }

                foreach (var node in story.Nodes.Where(item => item != null))
                {
                    var source = _nodes[node];
                    foreach (var transition in node.Transitions.Where(item => item != null))
                    {
                        if (transition.Target == null ||
                            !_nodes.TryGetValue(transition.Target, out var target))
                        {
                            continue;
                        }

                        var output = source.GetOutput(transition);
                        if (output == null)
                        {
                            continue;
                        }

                        AddElement(output.ConnectTo(target.Input));
                    }
                }
            }

            _loading = false;
            SelectNode(selectedNode);
        }

        public void SelectNode(StoryNode node)
        {
            _loading = true;
            ClearSelection();
            if (node != null && _nodes.TryGetValue(node, out var graphNode))
            {
                AddToSelection(graphNode);
            }

            _loading = false;
        }

        public override void AddToSelection(ISelectable selectable)
        {
            base.AddToSelection(selectable);
            if (!_loading && selectable is StoryGraphNode node)
            {
                _selectionChanged(node.Model);
            }
        }

        public override void ClearSelection()
        {
            base.ClearSelection();
            if (!_loading)
            {
                _selectionChanged(null);
            }
        }

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return this.Query<Port>()
                .ToList()
                .Where(port =>
                    port != startPort &&
                    port.node != startPort.node &&
                    port.direction != startPort.direction)
                .ToList();
        }

        private GraphViewChange HandleGraphViewChanged(GraphViewChange change)
        {
            if (_loading || _story == null)
            {
                return change;
            }

            var changed = false;

            if (change.elementsToRemove != null)
            {
                foreach (var edge in change.elementsToRemove.OfType<Edge>())
                {
                    if (edge.output?.userData is not StoryTransition transition ||
                        edge.output.node is not StoryGraphNode source ||
                        transition.Target == null)
                    {
                        continue;
                    }

                    Undo.RecordObject(source.Model, "Disconnect Story Branch");
                    transition.Target = null;
                    EditorUtility.SetDirty(source.Model);
                    changed = true;
                }
            }

            if (change.edgesToCreate != null)
            {
                foreach (var edge in change.edgesToCreate)
                {
                    if (edge.output?.userData is not StoryTransition transition ||
                        edge.output.node is not StoryGraphNode source ||
                        edge.input?.node is not StoryGraphNode target)
                    {
                        continue;
                    }

                    Undo.RecordObject(source.Model, "Connect Story Branch");
                    transition.Target = target.Model;
                    EditorUtility.SetDirty(source.Model);
                    changed = true;
                }
            }

            if (change.movedElements != null)
            {
                foreach (var graphNode in change.movedElements.OfType<StoryGraphNode>())
                {
                    var position = graphNode.GetPosition().position;
                    if (graphNode.Model.EditorPosition == position)
                    {
                        continue;
                    }

                    Undo.RecordObject(graphNode.Model, "Move Story Node");
                    graphNode.Model.EditorPosition = position;
                    EditorUtility.SetDirty(graphNode.Model);
                    changed = true;
                }
            }

            if (changed)
            {
                _dataChanged();
            }

            return change;
        }
    }

    internal sealed class StoryGraphNode : Node
    {
        private readonly Dictionary<StoryTransition, Port> _outputs = new();

        public StoryNode Model { get; }
        public Port Input { get; }

        public StoryGraphNode(InteractiveStory story, StoryNode model)
        {
            Model = model;
            title = $"{(story.StartNode == model ? "▶ " : string.Empty)}{NodeName(model)}";
            capabilities &= ~Capabilities.Deletable;

            Input = InstantiatePort(
                Orientation.Horizontal,
                Direction.Input,
                Port.Capacity.Multi,
                typeof(bool));
            Input.portName = "입력";
            inputContainer.Add(Input);

            var color = model.Type switch
            {
                StoryNodeType.Choice => new Color(0.18f, 0.42f, 0.72f),
                StoryNodeType.MiniGame => new Color(0.57f, 0.28f, 0.66f),
                StoryNodeType.Ending => new Color(0.55f, 0.25f, 0.25f),
                StoryNodeType.None => new Color(0.33f, 0.33f, 0.36f),
                _ => Color.gray
            };
            titleContainer.style.backgroundColor = color;

            extensionContainer.Add(new Label(
                $"{NodeTypeName(model.Type)} · {(model.Video == null ? "영상 없음" : model.Video.name)}"));

            if (!HasNoOutputs(model.Type))
            {
                foreach (var transition in model.Transitions.Where(item => item != null))
                {
                    var output = InstantiatePort(
                        Orientation.Horizontal,
                        Direction.Output,
                        Port.Capacity.Single,
                        typeof(bool));
                    output.portName = string.IsNullOrWhiteSpace(transition.Key)
                        ? "(문구/결과 키 없음)"
                        : transition.Key;
                    output.portColor = color;
                    output.userData = transition;
                    outputContainer.Add(output);
                    _outputs.Add(transition, output);
                }

                if (_outputs.Count == 0)
                {
                    extensionContainer.Add(new Label("Odin Inspector에서 분기를 추가하세요."));
                }
            }

            SetPosition(new Rect(model.EditorPosition, new Vector2(260f, 150f)));
            RefreshExpandedState();
            RefreshPorts();
        }

        public Port GetOutput(StoryTransition transition)
        {
            return _outputs.GetValueOrDefault(transition);
        }

        private static string NodeName(StoryNode node)
        {
            return string.IsNullOrWhiteSpace(node.DisplayName) ? node.name : node.DisplayName;
        }

        private static string NodeTypeName(StoryNodeType type)
        {
            return type switch
            {
                StoryNodeType.Choice => "객관식",
                StoryNodeType.MiniGame => "미니게임",
                StoryNodeType.Ending => "엔딩",
                StoryNodeType.None => "없음/자동",
                _ => type.ToString()
            };
        }

        private static bool HasNoOutputs(StoryNodeType type)
        {
            return type == StoryNodeType.Ending;
        }
    }
}
