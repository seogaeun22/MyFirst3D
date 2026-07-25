using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        private const int DefaultStartingAffection = 3;

        private static readonly Color Surface = Color.white;
        private static readonly Color SoftPink = new Color(1f, 0.89f, 0.93f, 1f);
        private static readonly Color MainPink = new Color(0.96f, 0.48f, 0.63f, 1f);
        private static readonly Color AccentPink = new Color(0.9f, 0.2f, 0.43f, 1f);
        private static readonly Color DeepPink = new Color(0.79f, 0.09f, 0.33f, 1f);
        private static readonly Color DarkText = new Color(0.22f, 0.2f, 0.22f, 1f);
        private static readonly Color SoftText = new Color(0.56f, 0.5f, 0.54f, 1f);
        private static readonly Color BorderColor = new Color(0.91f, 0.81f, 0.85f, 1f);
        private static readonly Color LockedColor = new Color(0.98f, 0.88f, 0.92f, 0.94f);

        private readonly Dictionary<string, VisualNovelRouteScene> _sceneById = new Dictionary<string, VisualNovelRouteScene>();
        private readonly HashSet<string> _unlockedSceneIds = new HashSet<string>();

        private RectTransform _root;
        private VisualNovelRouteScenarioConfig _scenario;
        private string _currentSceneId;
        private bool _flowchartFromTitle;
        private bool _showingFlowchart;
        private int _affection;
        private Text _affectionText;
        private string _routeNotice;
        private RectTransform _escapeMenu;
        private readonly HashSet<string> _completedMiniGameSceneIds = new HashSet<string>();

        public event Action ExitRequested;
        public event Action<string> MiniGameRequested;

        public void Begin(string sceneId, bool showFlowchart)
        {
            _root = GetComponent<RectTransform>();
            LoadScenario();
            LoadUnlocks();
            UnlockScene(GetStartSceneId());
            _completedMiniGameSceneIds.Clear();
            _affection = Mathf.Max(0, _scenario.startingAffection);

            if (showFlowchart)
            {
                _flowchartFromTitle = true;
                ShowFlowchart();
                return;
            }

            ShowScene(string.IsNullOrWhiteSpace(sceneId) ? GetStartSceneId() : sceneId);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ToggleEscapeMenu();
            }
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
            _showingFlowchart = false;
            UnlockScene(scene.id);
            ClearChildren();
            BuildBackground();
            AddAffectionHud();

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
            titleOutline.effectDistance = new Vector2(3f, -3f);

            if (IsEnding(scene))
            {
                AddRouteNotice();
                AddEndingScoreNote(scene);
                AddEndingReturnButton(scene);
                return;
            }

            AddRouteNotice();
            AddMiniGameSlot(scene);
            AddChoiceList(scene);
        }

        private void AddAffectionHud()
        {
            var panel = WordSentenceClickUi.AddRoundedPanel("Affection Badge", _root, Surface);
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(250f, 56f), new Vector2(-690f, 456f));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(2f, -2f);

            _affectionText = WordSentenceClickUi.AddText(
                "Affection Badge Text",
                panel.rectTransform,
                string.Empty,
                22,
                TextAnchor.MiddleCenter,
                DeepPink,
                FontStyle.Bold);
            _affectionText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(_affectionText.rectTransform, 14f, 14f, 5f, 5f);
            UpdateAffectionText();
        }

        private void AddRouteNotice()
        {
            if (string.IsNullOrWhiteSpace(_routeNotice))
            {
                return;
            }

            var notice = WordSentenceClickUi.AddText(
                "Route Notice",
                _root,
                _routeNotice,
                20,
                TextAnchor.MiddleCenter,
                SoftText,
                FontStyle.Bold);
            notice.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(notice.rectTransform, new Vector2(960f, 40f), new Vector2(0f, 182f));
            _routeNotice = string.Empty;
        }

        private void AddEndingScoreNote(VisualNovelRouteScene scene)
        {
            var note = WordSentenceClickUi.AddText(
                "Ending Affection Note",
                _root,
                IsBadEnding(scene) ? "호감도와 관계없이 배드엔딩입니다." : $"최종 호감도 {_affection}",
                24,
                TextAnchor.MiddleCenter,
                SoftText,
                FontStyle.Bold);
            note.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(note.rectTransform, new Vector2(760f, 48f), new Vector2(0f, 154f));
        }

        private void AddChoiceList(VisualNovelRouteScene scene)
        {
            var choiceStartY = HasMiniGameSlot(scene) ? -22f : ChoiceStartY;
            var heading = WordSentenceClickUi.AddText(
                "Choices Heading",
                _root,
                "선택지",
                32,
                TextAnchor.MiddleCenter,
                DarkText,
                FontStyle.Bold);
            heading.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(heading.rectTransform, new Vector2(520f, 48f), new Vector2(0f, choiceStartY + 54f));

            if (scene.choices == null || scene.choices.Length == 0)
            {
                AddRouteButton("Main Return Button", "메인화면으로", new Vector2(0f, 0f), MainPink, ReturnToTitle);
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
                AddRouteButton(
                    "Choice " + (choiceIndex + 1),
                    BuildChoiceLabel(choiceIndex, choice),
                    new Vector2(0f, choiceStartY - (choiceIndex + 1) * ChoiceGap),
                    PickChoiceColor(choiceIndex),
                    () => Choose(choice));
            }
        }

        private static string BuildChoiceLabel(int choiceIndex, VisualNovelRouteChoice choice)
        {
            var label = $"{choiceIndex + 1}. {choice.label}";
            if (choice.affectionDelta != 0)
            {
                label += choice.affectionDelta > 0
                    ? $"  호감도 +{choice.affectionDelta}"
                    : $"  호감도 {choice.affectionDelta}";
            }

            if (choice.minAffection > 0)
            {
                label += $"  필요 {choice.minAffection}";
            }

            return label;
        }

        private void AddMiniGameSlot(VisualNovelRouteScene scene)
        {
            if (!HasMiniGameSlot(scene))
            {
                return;
            }

            var slot = scene.miniGame;
            var shadow = WordSentenceClickUi.AddRoundedPanel("Route Mini Game Slot Shadow", _root, new Color(0.79f, 0.09f, 0.33f, 0.1f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(880f, 148f), new Vector2(0f, 106f));

            var panel = WordSentenceClickUi.AddRoundedPanel("Route Mini Game Slot", _root, Surface);
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(872f, 142f), new Vector2(0f, 116f));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(2f, -2f);

            var accent = WordSentenceClickUi.AddPillPanel("Route Mini Game Slot Accent", panel.rectTransform, MainPink);
            WordSentenceClickUi.Center(accent.rectTransform, new Vector2(12f, 98f), new Vector2(-408f, 0f));

            var title = WordSentenceClickUi.AddText(
                "Route Mini Game Slot Title",
                panel.rectTransform,
                string.IsNullOrWhiteSpace(slot.title) ? "예시 미니게임" : slot.title,
                30,
                TextAnchor.MiddleLeft,
                DarkText,
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(title.rectTransform, 40f, 270f, 20f, 72f);

            var description = WordSentenceClickUi.AddText(
                "Route Mini Game Slot Description",
                panel.rectTransform,
                string.IsNullOrWhiteSpace(slot.description) ? "분기 사이에 끼워 넣을 수 있는 미니게임 칸" : slot.description,
                21,
                TextAnchor.MiddleLeft,
                SoftText);
            WordSentenceClickUi.UseLightFont(description);
            description.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(description.rectTransform, 40f, 270f, 72f, 20f);

            var buttonImage = WordSentenceClickUi.AddPillPanel("Route Mini Game Slot Button", panel.rectTransform, AccentPink);
            var button = buttonImage.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(220f, 62f), new Vector2(294f, 0f));
            var buttonText = WordSentenceClickUi.AddText(
                "Route Mini Game Slot Button Text",
                button,
                string.IsNullOrWhiteSpace(slot.buttonLabel) ? "미니게임 시작" : slot.buttonLabel,
                23,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            buttonText.resizeTextForBestFit = true;
            buttonText.resizeTextMinSize = 15;
            buttonText.resizeTextMaxSize = 23;
            WordSentenceClickUi.Stretch(buttonText.rectTransform, 18f, 18f, 6f, 6f);

            WordSentenceClickUi.AddPressFeedback(button);
            AddClick(button, () => RequestMiniGame(slot.kind));
        }

        private static bool HasMiniGameSlot(VisualNovelRouteScene scene)
        {
            return scene != null &&
                   scene.miniGame != null &&
                   !string.IsNullOrWhiteSpace(scene.miniGame.kind);
        }

        private void AddEndingReturnButton(VisualNovelRouteScene scene)
        {
            var label = IsBadEnding(scene) ? "배드엔딩 저장 후 메인화면으로" : "엔딩 저장 후 메인화면으로";
            AddRouteButton("Ending Return", label, new Vector2(0f, 28f), GetSceneTitleColor(scene), ReturnToTitle);
        }

        private void Choose(VisualNovelRouteChoice choice)
        {
            if (choice == null)
            {
                return;
            }

            ApplyAffection(choice.affectionDelta);
            var targetId = ResolveChoiceTarget(choice);
            if (string.IsNullOrWhiteSpace(targetId) || !_sceneById.ContainsKey(targetId))
            {
                Debug.LogWarning($"Route target was not found: {targetId}");
                return;
            }

            UnlockScene(targetId);
            ShowScene(targetId);
        }

        private string ResolveChoiceTarget(VisualNovelRouteChoice choice)
        {
            if (choice.minAffection > 0 &&
                _affection < choice.minAffection &&
                !string.IsNullOrWhiteSpace(choice.fallbackTargetId))
            {
                _routeNotice = $"호감도 {_affection}. 필요한 호감도 {choice.minAffection}에 닿지 못했습니다.";
                return choice.fallbackTargetId;
            }

            return choice.targetId;
        }

        private void ApplyAffection(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            _affection = Mathf.Max(0, _affection + delta);
            _routeNotice = delta > 0 ? $"호감도 +{delta}" : $"호감도 {delta}";
            UpdateAffectionText();
        }

        public void ApplyMiniGameResult(string resultKey)
        {
            if (string.IsNullOrWhiteSpace(_currentSceneId) ||
                _completedMiniGameSceneIds.Contains(_currentSceneId) ||
                !_sceneById.TryGetValue(_currentSceneId, out var scene) ||
                scene.miniGame == null)
            {
                return;
            }

            _completedMiniGameSceneIds.Add(_currentSceneId);
            var success = IsSuccessResultKey(resultKey);
            ApplyAffection(success ? scene.miniGame.successAffectionDelta : scene.miniGame.failureAffectionDelta);
        }

        private static bool IsSuccessResultKey(string resultKey)
        {
            if (string.IsNullOrWhiteSpace(resultKey))
            {
                return false;
            }

            var key = resultKey.ToLowerInvariant();
            return !key.Contains("failure") &&
                   !key.Contains("fail") &&
                   !key.Contains("no_mic") &&
                   !key.Contains("closed");
        }

        private void UpdateAffectionText()
        {
            if (_affectionText != null)
            {
                _affectionText.text = $"호감도 {_affection}";
            }
        }

        private void RequestMiniGame(string miniGameKind)
        {
            if (string.IsNullOrWhiteSpace(miniGameKind))
            {
                return;
            }

            HideEscapeMenu();
            MiniGameRequested?.Invoke(miniGameKind.Trim());
        }

        private void ShowFlowchart()
        {
            _showingFlowchart = true;
            ClearChildren();
            BuildBackground();
            var visibleSceneIds = BuildFlowVisibleSceneIds();
            var viewport = AddFlowViewport();
            var content = AddFlowContent(viewport, visibleSceneIds);
            DrawFlowLines(content, visibleSceneIds);
            DrawFlowNodes(content, visibleSceneIds);

            var title = WordSentenceClickUi.AddText(
                "Flowchart Title",
                _root,
                "FLOWCHART",
                58,
                TextAnchor.MiddleCenter,
                DeepPink,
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
                        ? new Color(0.9f, 0.2f, 0.43f, 0.62f)
                        : new Color(0.91f, 0.81f, 0.85f, 0.55f);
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
                outline.effectColor = unlocked ? Color.white : BorderColor;
                outline.effectDistance = new Vector2(2f, -2f);

                var text = WordSentenceClickUi.AddText(
                    "Flow Node Text",
                    rect,
                    unlocked ? scene.title : "?",
                    15,
                    TextAnchor.MiddleCenter,
                    unlocked ? Color.white : SoftText,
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

        private void ToggleEscapeMenu()
        {
            if (_escapeMenu != null)
            {
                HideEscapeMenu();
                return;
            }

            ShowEscapeMenu();
        }

        private void ShowEscapeMenu()
        {
            if (_escapeMenu != null)
            {
                return;
            }

            var overlay = WordSentenceClickUi.AddPanel("Route Escape Menu Overlay", _root, new Color(1f, 0.97f, 0.98f, 0.58f));
            overlay.raycastTarget = true;
            _escapeMenu = overlay.rectTransform;
            WordSentenceClickUi.Stretch(_escapeMenu, 0f, 0f, 0f, 0f);

            var panel = WordSentenceClickUi.AddRoundedPanel("Route Escape Menu Panel", _escapeMenu, Surface);
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(430f, 390f), new Vector2(570f, 86f));
            var panelOutline = panel.gameObject.AddComponent<Outline>();
            panelOutline.effectColor = BorderColor;
            panelOutline.effectDistance = new Vector2(2f, -2f);

            var title = WordSentenceClickUi.AddText(
                "Route Escape Menu Title",
                panel.rectTransform,
                "MENU",
                36,
                TextAnchor.MiddleCenter,
                DeepPink,
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(360f, 54f), new Vector2(0f, 132f));

            var y = 58f;
            AddMenuButton(panel.rectTransform, "Route Menu Title Button", "TITLE", new Vector2(0f, y), ReturnToTitle);
            y -= 78f;

            if (_showingFlowchart)
            {
                if (!_flowchartFromTitle && !string.IsNullOrWhiteSpace(_currentSceneId))
                {
                    AddMenuButton(panel.rectTransform, "Route Menu Back Button", "BACK", new Vector2(0f, y), () =>
                    {
                        HideEscapeMenu();
                        ShowScene(_currentSceneId);
                    });
                    y -= 78f;
                }
            }
            else
            {
                AddMenuButton(panel.rectTransform, "Route Menu Flowchart Button", "FLOWCHART", new Vector2(0f, y), () =>
                {
                    _flowchartFromTitle = false;
                    HideEscapeMenu();
                    ShowFlowchart();
                });
                y -= 78f;
            }

            AddMenuButton(panel.rectTransform, "Route Menu Close Button", "CLOSE", new Vector2(0f, y), HideEscapeMenu);
        }

        private void HideEscapeMenu()
        {
            if (_escapeMenu == null)
            {
                return;
            }

            Destroy(_escapeMenu.gameObject);
            _escapeMenu = null;
        }

        private RectTransform AddMenuButton(RectTransform parent, string name, string label, Vector2 offset, Action onClick)
        {
            var image = WordSentenceClickUi.AddPillPanel(name, parent, MainPink);
            var button = image.rectTransform;
            WordSentenceClickUi.Center(button, new Vector2(322f, 58f), offset);

            var text = WordSentenceClickUi.AddText(name + " Text", button, label, 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            text.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(text.rectTransform, 18f, 18f, 6f, 6f);

            WordSentenceClickUi.AddPressFeedback(button);
            AddClick(button, onClick);
            return button;
        }

        private RectTransform AddRouteButton(string name, string label, Vector2 offset, Color color, Action onClick)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", _root, new Color(0.79f, 0.09f, 0.33f, 0.12f));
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
            textOutline.effectColor = new Color(0.2f, 0.08f, 0.13f, 0.7f);
            textOutline.effectDistance = new Vector2(2f, -2f);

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
                return DeepPink;
            }

            if (IsEnding(scene))
            {
                return AccentPink;
            }

            return MainPink;
        }

        private static Color PickChoiceColor(int index)
        {
            return (index % 4) switch
            {
                0 => MainPink,
                1 => new Color(0.98f, 0.58f, 0.7f, 1f),
                2 => new Color(0.94f, 0.42f, 0.58f, 1f),
                _ => AccentPink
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
            _escapeMenu = null;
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
                startingAffection = DefaultStartingAffection,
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
        public int startingAffection;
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
        public VisualNovelRouteMiniGame miniGame;
        public VisualNovelRouteChoice[] choices;
    }

    [Serializable]
    public sealed class VisualNovelRouteMiniGame
    {
        public string kind;
        public int successAffectionDelta = 1;
        public int failureAffectionDelta = -1;
        public string title;
        public string description;
        public string buttonLabel;
    }

    [Serializable]
    public sealed class VisualNovelRouteChoice
    {
        public string label;
        public string targetId;
        public int affectionDelta;
        public int minAffection;
        public string fallbackTargetId;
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
