using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Visual Novel Route Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class VisualNovelRouteGame : MonoBehaviour
    {
        public const string StartSceneId = "prologue_nexon_hall";

        private const string ScenarioResourcePath = "WordSentenceClickPrototype/VisualNovelRouteScenario";
        private const string UnlocksPlayerPrefsKey = "MyFirst3D.VisualNovelRoute.Unlocks.v1";
        private const float ChoiceStartY = 116f;
        private const float ChoiceGap = 84f;
        private const float FlowNodeWidth = 152f;
        private const float FlowNodeHeight = 54f;
        private const float FlowViewportWidth = 1640f;
        private const float FlowViewportHeight = 920f;
        private const float FlowContentMinWidth = 2320f;
        private const float FlowContentPadding = 360f;

        private static readonly Color TitlePink = new Color(0.95f, 0.07f, 0.46f, 1f);
        private static readonly Color DarkText = new Color(0.2f, 0.16f, 0.24f, 1f);
        private static readonly Color SoftText = new Color(0.46f, 0.38f, 0.5f, 1f);
        private static readonly Color LockedColor = new Color(0.56f, 0.52f, 0.58f, 0.62f);
        private static readonly Color UnlockedColor = new Color(1f, 0.38f, 0.62f, 1f);
        private static readonly Color BadEndingColor = new Color(0.78f, 0.12f, 0.2f, 1f);
        private static readonly Color EndingColor = new Color(0.42f, 0.64f, 1f, 1f);

        private readonly Dictionary<string, VisualNovelRouteScene> _sceneById = new Dictionary<string, VisualNovelRouteScene>();
        private readonly HashSet<string> _unlockedSceneIds = new HashSet<string>();

        private RectTransform _root;
        private VisualNovelRouteScenarioConfig _scenario;
        private string _currentSceneId;
        private bool _flowchartFromTitle;

        public event Action ExitRequested;

        public void Begin(string sceneId, bool showFlowchart)
        {
            _root = GetComponent<RectTransform>();
            LoadScenario();
            LoadUnlocks();
            UnlockScene(GetStartSceneId());

            if (showFlowchart)
            {
                _flowchartFromTitle = true;
                ShowFlowchart();
                return;
            }

            ShowScene(string.IsNullOrWhiteSpace(sceneId) ? GetStartSceneId() : sceneId);
        }

        private void LoadScenario()
        {
            _scenario = null;
            var asset = Resources.Load<TextAsset>(ScenarioResourcePath);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    _scenario = JsonUtility.FromJson<VisualNovelRouteScenarioConfig>(asset.text);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Failed to parse visual novel route scenario: {exception.Message}");
                }
            }

            if (_scenario == null || _scenario.scenes == null || _scenario.scenes.Length == 0)
            {
                _scenario = CreateFallbackScenario();
            }

            _sceneById.Clear();
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null || string.IsNullOrWhiteSpace(scene.id))
                {
                    continue;
                }

                _sceneById[scene.id] = scene;
                scene.choices ??= Array.Empty<VisualNovelRouteChoice>();
            }
        }

        private void LoadUnlocks()
        {
            _unlockedSceneIds.Clear();
            var saved = PlayerPrefs.GetString(UnlocksPlayerPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(saved))
            {
                return;
            }

            var ids = saved.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var id in ids)
            {
                if (_sceneById.ContainsKey(id))
                {
                    _unlockedSceneIds.Add(id);
                }
            }
        }

        private void SaveUnlocks()
        {
            PlayerPrefs.SetString(UnlocksPlayerPrefsKey, string.Join(";", _unlockedSceneIds));
            PlayerPrefs.Save();
        }

        private void ShowScene(string sceneId)
        {
            if (!_sceneById.TryGetValue(sceneId, out var scene))
            {
                scene = _sceneById[GetStartSceneId()];
            }

            _currentSceneId = scene.id;
            _flowchartFromTitle = false;
            UnlockScene(scene.id);
            ClearChildren();
            BuildBackground();
            AddTopButton("타이틀", new Vector2(720f, 466f), ReturnToTitle);
            if (!IsEnding(scene))
            {
                AddTopButton("흐름도", new Vector2(520f, 466f), () =>
                {
                    _flowchartFromTitle = false;
                    ShowFlowchart();
                });
            }

            var chapterText = WordSentenceClickUi.AddText(
                "Route Chapter",
                _root,
                scene.chapter,
                30,
                TextAnchor.MiddleCenter,
                SoftText,
                FontStyle.Bold);
            chapterText.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(chapterText.rectTransform, new Vector2(760f, 52f), new Vector2(0f, 306f));

            var title = WordSentenceClickUi.AddText(
                "Route Scene Title",
                _root,
                scene.title,
                58,
                TextAnchor.MiddleCenter,
                GetSceneTitleColor(scene),
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(1120f, 92f), new Vector2(0f, 246f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Color.white;
            titleOutline.effectDistance = new Vector2(4f, -4f);

            if (IsEnding(scene))
            {
                AddEndingReturnButton(scene);
                return;
            }

            AddChoiceList(scene);
        }

        private void AddChoiceList(VisualNovelRouteScene scene)
        {
            var heading = WordSentenceClickUi.AddText(
                "Choices Heading",
                _root,
                "선택지",
                32,
                TextAnchor.MiddleCenter,
                DarkText,
                FontStyle.Bold);
            heading.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(heading.rectTransform, new Vector2(520f, 48f), new Vector2(0f, ChoiceStartY + 54f));

            if (scene.choices == null || scene.choices.Length == 0)
            {
                AddRouteButton("Main Return Button", "메인화면으로", new Vector2(0f, 0f), new Color(0.62f, 0.46f, 1f, 1f), ReturnToTitle);
                return;
            }

            for (var i = 0; i < scene.choices.Length; i++)
            {
                var choice = scene.choices[i];
                if (choice == null)
                {
                    continue;
                }

                var choiceIndex = i;
                var targetId = choice.targetId;
                AddRouteButton(
                    "Choice " + (choiceIndex + 1),
                    $"{choiceIndex + 1}. {choice.label}",
                    new Vector2(0f, ChoiceStartY - (choiceIndex + 1) * ChoiceGap),
                    PickChoiceColor(choiceIndex),
                    () => Choose(targetId));
            }
        }

        private void AddEndingReturnButton(VisualNovelRouteScene scene)
        {
            var label = IsBadEnding(scene) ? "배드엔딩 저장 후 메인화면으로" : "엔딩 저장 후 메인화면으로";
            AddRouteButton("Ending Return", label, new Vector2(0f, 28f), GetSceneTitleColor(scene), ReturnToTitle);
        }

        private void Choose(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId) || !_sceneById.ContainsKey(targetId))
            {
                Debug.LogWarning($"Route target was not found: {targetId}");
                return;
            }

            UnlockScene(targetId);
            ShowScene(targetId);
        }

        private void ShowFlowchart()
        {
            ClearChildren();
            BuildBackground();
            var visibleSceneIds = BuildFlowVisibleSceneIds();
            var viewport = AddFlowViewport();
            var content = AddFlowContent(viewport, visibleSceneIds);
            DrawFlowLines(content, visibleSceneIds);
            DrawFlowNodes(content, visibleSceneIds);

            AddTopButton("타이틀", new Vector2(720f, 466f), ReturnToTitle);
            if (!_flowchartFromTitle && !string.IsNullOrWhiteSpace(_currentSceneId))
            {
                AddTopButton("돌아가기", new Vector2(520f, 466f), () => ShowScene(_currentSceneId));
            }

            var title = WordSentenceClickUi.AddText(
                "Flowchart Title",
                _root,
                "흐름도",
                58,
                TextAnchor.MiddleCenter,
                TitlePink,
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(680f, 82f), new Vector2(0f, 420f));
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(4f, -4f);
        }

        private RectTransform AddFlowViewport()
        {
            var image = WordSentenceClickUi.AddPanel("Flowchart Viewport", _root, new Color(1f, 1f, 1f, 0f));
            image.raycastTarget = true;
            var viewport = image.rectTransform;
            WordSentenceClickUi.Center(viewport, new Vector2(FlowViewportWidth, FlowViewportHeight), new Vector2(0f, -48f));

            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            return viewport;
        }

        private RectTransform AddFlowContent(RectTransform viewport, HashSet<string> visibleSceneIds)
        {
            var bounds = CalculateFlowBounds(visibleSceneIds);
            var contentWidth = Mathf.Max(FlowContentMinWidth, bounds.x + FlowContentPadding * 2f);
            var contentHeight = Mathf.Max(FlowViewportHeight, bounds.y + 220f);
            var content = WordSentenceClickUi.AddRect("Flowchart Tree", viewport);
            WordSentenceClickUi.Center(content, new Vector2(contentWidth, contentHeight), Vector2.zero);

            var maxHorizontalOffset = Mathf.Max(0f, (contentWidth - FlowViewportWidth) * 0.5f);
            content.anchoredPosition = new Vector2(GetInitialFlowOffsetX(maxHorizontalOffset), 0f);

            var pan = viewport.gameObject.AddComponent<VisualNovelFlowchartPan>();
            pan.Configure(content, maxHorizontalOffset);
            return content;
        }

        private Vector2 CalculateFlowBounds(HashSet<string> visibleSceneIds)
        {
            var minX = 0f;
            var maxX = 0f;
            var minY = 0f;
            var maxY = 0f;
            var hasAny = false;

            foreach (var scene in _scenario.scenes)
            {
                if (scene == null || !visibleSceneIds.Contains(scene.id))
                {
                    continue;
                }

                if (!hasAny)
                {
                    minX = scene.flowX;
                    maxX = scene.flowX;
                    minY = scene.flowY;
                    maxY = scene.flowY;
                    hasAny = true;
                    continue;
                }

                minX = Mathf.Min(minX, scene.flowX);
                maxX = Mathf.Max(maxX, scene.flowX);
                minY = Mathf.Min(minY, scene.flowY);
                maxY = Mathf.Max(maxY, scene.flowY);
            }

            return new Vector2(maxX - minX + FlowNodeWidth, maxY - minY + FlowNodeHeight);
        }

        private float GetInitialFlowOffsetX(float maxHorizontalOffset)
        {
            var focusId = !string.IsNullOrWhiteSpace(_currentSceneId) ? _currentSceneId : GetStartSceneId();
            if (!_sceneById.TryGetValue(focusId, out var focusScene))
            {
                return 0f;
            }

            return Mathf.Clamp(-focusScene.flowX, -maxHorizontalOffset, maxHorizontalOffset);
        }

        private HashSet<string> BuildFlowVisibleSceneIds()
        {
            var visibleSceneIds = new HashSet<string>();
            foreach (var sceneId in _unlockedSceneIds)
            {
                if (_sceneById.ContainsKey(sceneId))
                {
                    visibleSceneIds.Add(sceneId);
                }
            }

            visibleSceneIds.Add(GetStartSceneId());
            foreach (var sceneId in _unlockedSceneIds)
            {
                if (!_sceneById.TryGetValue(sceneId, out var scene) || scene.choices == null)
                {
                    continue;
                }

                foreach (var choice in scene.choices)
                {
                    if (choice != null && _sceneById.ContainsKey(choice.targetId))
                    {
                        visibleSceneIds.Add(choice.targetId);
                    }
                }
            }

            return visibleSceneIds;
        }

        private void DrawFlowLines(RectTransform content, HashSet<string> visibleSceneIds)
        {
            var drawn = new HashSet<string>();
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null ||
                    scene.choices == null ||
                    !_unlockedSceneIds.Contains(scene.id) ||
                    !visibleSceneIds.Contains(scene.id))
                {
                    continue;
                }

                var from = new Vector2(scene.flowX, scene.flowY);
                for (var i = 0; i < scene.choices.Length; i++)
                {
                    var targetId = scene.choices[i]?.targetId;
                    if (string.IsNullOrWhiteSpace(targetId) ||
                        !_sceneById.TryGetValue(targetId, out var target) ||
                        !visibleSceneIds.Contains(targetId))
                    {
                        continue;
                    }

                    var key = scene.id + ">" + targetId;
                    if (!drawn.Add(key))
                    {
                        continue;
                    }

                    var targetUnlocked = _unlockedSceneIds.Contains(targetId);
                    var color = targetUnlocked
                        ? new Color(1f, 0.42f, 0.64f, 0.72f)
                        : new Color(0.52f, 0.48f, 0.56f, 0.26f);
                    AddLine(content, from, new Vector2(target.flowX, target.flowY), color);
                }
            }
        }

        private void DrawFlowNodes(RectTransform content, HashSet<string> visibleSceneIds)
        {
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null || !visibleSceneIds.Contains(scene.id))
                {
                    continue;
                }

                var unlocked = _unlockedSceneIds.Contains(scene.id);
                var color = unlocked ? GetSceneTitleColor(scene) : LockedColor;
                var node = WordSentenceClickUi.AddPillPanel("Flow Node " + scene.id, content, color);
                var rect = node.rectTransform;
                WordSentenceClickUi.Center(rect, new Vector2(FlowNodeWidth, FlowNodeHeight), new Vector2(scene.flowX, scene.flowY));
                node.raycastTarget = unlocked;
                var outline = node.gameObject.AddComponent<Outline>();
                outline.effectColor = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.34f);
                outline.effectDistance = new Vector2(2f, -2f);

                var text = WordSentenceClickUi.AddText(
                    "Flow Node Text",
                    rect,
                    unlocked ? scene.title : "?",
                    15,
                    TextAnchor.MiddleCenter,
                    Color.white,
                    FontStyle.Bold);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 10;
                text.resizeTextMaxSize = 15;
                WordSentenceClickUi.Stretch(text.rectTransform, 12f, 12f, 6f, 6f);

                if (!unlocked)
                {
                    continue;
                }

                WordSentenceClickUi.AddPressFeedback(rect);
                AddClick(rect, () => ShowScene(scene.id));
            }
        }

        private RectTransform AddRouteButton(string name, string label, Vector2 offset, Color color, Action onClick)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", _root, new Color(0.26f, 0.1f, 0.22f, 0.22f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(780f, 72f), offset + new Vector2(0f, -8f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, _root, color);
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(772f, 70f), offset);
            var buttonOutline = buttonImage.gameObject.AddComponent<Outline>();
            buttonOutline.effectColor = Color.white;
            buttonOutline.effectDistance = new Vector2(2f, -2f);

            var text = WordSentenceClickUi.AddText(name + " Label", button, label, 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = 26;
            WordSentenceClickUi.Stretch(text.rectTransform, 30f, 30f, 8f, 8f);
            var textOutline = text.gameObject.AddComponent<Outline>();
            textOutline.effectColor = new Color(0.18f, 0.06f, 0.18f, 0.86f);
            textOutline.effectDistance = new Vector2(2f, -2f);

            WordSentenceClickUi.AddPressFeedback(button);
            AddClick(button, onClick);
            return button;
        }

        private RectTransform AddTopButton(string label, Vector2 offset, Action onClick)
        {
            var image = WordSentenceClickUi.AddPillPanel("Route Top " + label, _root, new Color(0.34f, 0.2f, 0.48f, 0.96f));
            var button = image.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(170f, 50f), offset);

            var text = WordSentenceClickUi.AddText("Route Top " + label + " Text", button, label, 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            text.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(text.rectTransform, 12f, 12f, 4f, 4f);

            WordSentenceClickUi.AddPressFeedback(button);
            AddClick(button, onClick);
            return button;
        }

        private static void AddLine(RectTransform parent, Vector2 from, Vector2 to, Color color)
        {
            var delta = to - from;
            var length = Mathf.Max(1f, delta.magnitude);
            var image = WordSentenceClickUi.AddPanel("Flow Line", parent, color);
            image.raycastTarget = false;
            var rect = image.rectTransform;
            WordSentenceClickUi.Center(rect, new Vector2(length, 4f), (from + to) * 0.5f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            rect.SetAsFirstSibling();
        }

        private void BuildBackground()
        {
            var background = WordSentenceClickUi.AddTitleGradient("Route Background", _root);
            background.raycastTarget = false;
            WordSentenceClickUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var leftGlow = WordSentenceClickUi.AddCircle("Route Left Glow", _root, new Color(1f, 0.42f, 0.64f, 0.1f), true);
            leftGlow.raycastTarget = false;
            WordSentenceClickUi.Center(leftGlow.rectTransform, new Vector2(780f, 780f), new Vector2(-690f, 260f));

            var rightGlow = WordSentenceClickUi.AddCircle("Route Right Glow", _root, new Color(0.42f, 0.72f, 1f, 0.1f), true);
            rightGlow.raycastTarget = false;
            WordSentenceClickUi.Center(rightGlow.rectTransform, new Vector2(840f, 840f), new Vector2(720f, -260f));
        }

        private void UnlockScene(string sceneId)
        {
            if (string.IsNullOrWhiteSpace(sceneId) || !_sceneById.ContainsKey(sceneId))
            {
                return;
            }

            if (_unlockedSceneIds.Add(sceneId))
            {
                SaveUnlocks();
            }
        }

        private string GetStartSceneId()
        {
            return string.IsNullOrWhiteSpace(_scenario.startSceneId) ? StartSceneId : _scenario.startSceneId;
        }

        private static bool IsEnding(VisualNovelRouteScene scene)
        {
            return string.Equals(scene.kind, "ending", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(scene.kind, "badEnding", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsBadEnding(VisualNovelRouteScene scene)
        {
            return string.Equals(scene.kind, "badEnding", StringComparison.OrdinalIgnoreCase);
        }

        private static Color GetSceneTitleColor(VisualNovelRouteScene scene)
        {
            if (IsBadEnding(scene))
            {
                return BadEndingColor;
            }

            if (IsEnding(scene))
            {
                return EndingColor;
            }

            return UnlockedColor;
        }

        private static Color PickChoiceColor(int index)
        {
            return (index % 4) switch
            {
                0 => new Color(1f, 0.38f, 0.62f, 1f),
                1 => new Color(0.36f, 0.74f, 0.82f, 1f),
                2 => new Color(0.56f, 0.74f, 0.42f, 1f),
                _ => new Color(0.62f, 0.46f, 1f, 1f)
            };
        }

        private static void AddClick(RectTransform target, Action action)
        {
            var button = target.GetComponent<Button>() ?? target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action?.Invoke());
        }

        private void ReturnToTitle()
        {
            ExitRequested?.Invoke();
        }

        private void ClearChildren()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private static VisualNovelRouteScenarioConfig CreateFallbackScenario()
        {
            return new VisualNovelRouteScenarioConfig
            {
                startSceneId = StartSceneId,
                scenes = new[]
                {
                    new VisualNovelRouteScene
                    {
                        id = StartSceneId,
                        chapter = "프롤로그",
                        title = "시나리오 데이터 없음",
                        kind = "scene",
                        flowX = 0f,
                        flowY = 0f,
                        choices = Array.Empty<VisualNovelRouteChoice>()
                    }
                }
            };
        }
    }

    [Serializable]
    public sealed class VisualNovelRouteScenarioConfig
    {
        public string startSceneId;
        public VisualNovelRouteScene[] scenes;
    }

    [Serializable]
    public sealed class VisualNovelRouteScene
    {
        public string id;
        public string chapter;
        public string title;
        public string kind;
        public float flowX;
        public float flowY;
        public VisualNovelRouteChoice[] choices;
    }

    [Serializable]
    public sealed class VisualNovelRouteChoice
    {
        public string label;
        public string targetId;
    }

    internal sealed class VisualNovelFlowchartPan :
        MonoBehaviour,
        IPointerDownHandler,
        IBeginDragHandler,
        IDragHandler,
        IScrollHandler
    {
        private RectTransform _content;
        private RectTransform _viewport;
        private Vector2 _dragStartLocal;
        private Vector2 _contentStartPosition;
        private float _maxHorizontalOffset;

        public void Configure(RectTransform content, float maxHorizontalOffset)
        {
            _content = content;
            _viewport = GetComponent<RectTransform>();
            _maxHorizontalOffset = Mathf.Max(0f, maxHorizontalOffset);
            ClampContent();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            BeginDrag(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            BeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_content == null || _viewport == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _viewport,
                    eventData.position,
                    eventData.pressEventCamera,
                    out var localPointer))
            {
                return;
            }

            SetContentPosition(_contentStartPosition + new Vector2(localPointer.x - _dragStartLocal.x, 0f));
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_content == null)
            {
                return;
            }

            SetContentPosition(_content.anchoredPosition + new Vector2(eventData.scrollDelta.y * 72f, 0f));
        }

        private void BeginDrag(PointerEventData eventData)
        {
            if (_content == null || _viewport == null)
            {
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _viewport,
                eventData.position,
                eventData.pressEventCamera,
                out _dragStartLocal);
            _contentStartPosition = _content.anchoredPosition;
        }

        private void SetContentPosition(Vector2 position)
        {
            if (_content == null)
            {
                return;
            }

            position.x = Mathf.Clamp(position.x, -_maxHorizontalOffset, _maxHorizontalOffset);
            position.y = 0f;
            _content.anchoredPosition = position;
        }

        private void ClampContent()
        {
            if (_content != null)
            {
                SetContentPosition(_content.anchoredPosition);
            }
        }
    }
}
