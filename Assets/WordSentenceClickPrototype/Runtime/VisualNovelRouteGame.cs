using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;
using MiniGameUi = MyFirst3D.CardPresentation.CardPresentationMiniGameUi;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Visual Novel Route Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class VisualNovelRouteGame : MonoBehaviour
    {
        public const string StartSceneId = "game_start";

        private const string ScenarioResourcePath = "WordSentenceClickPrototype/VisualNovelRouteScenario";
        private const string VideoAudioMixerResourcePath = "WordSentenceClickPrototype/RouteVideoAudioMixer";
        private const string UnlocksPlayerPrefsKey = "MyFirst3D.VisualNovelRoute.Unlocks.v2";
        private const float ChoiceStartY = 116f;
        private const float ChoiceGap = 84f;
        private const float FlowNodeWidth = 320f;
        private const float FlowNodeHeight = 96f;
        private const float FlowViewportWidth = 1640f;
        private const float FlowViewportHeight = 820f;
        private const float FlowColumnGap = 440f;
        private const float FlowColumnMergeThreshold = 160f;
        private const float FlowRowSourceStep = 120f;
        private const float FlowRowGap = 128f;
        private const float FlowScrollEdgeMargin = 96f;
        private const float FlowVerticalEdgeMargin = 36f;
        private const float FlowConnectorStemLength = 54f;
        private const float FlowLineThickness = 6f;
        private const int DefaultStartingAffection = 3;

        private static readonly Color EscapeSurface = MiniGameUi.Card;
        private static readonly Color EscapeOverlay = new Color(MiniGameUi.Ink.r, MiniGameUi.Ink.g, MiniGameUi.Ink.b, 0.48f);
        private static readonly Color EscapeBorder = MiniGameUi.Border;
        private static readonly Color EscapeInk = MiniGameUi.Ink;
        private static readonly Color EscapeMuted = MiniGameUi.Muted;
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
        private readonly HashSet<string> _visitedSceneIds = new HashSet<string>();

        private RectTransform _root;
        private VisualNovelRouteScenarioConfig _scenario;
        private string _currentSceneId;
        private bool _flowchartFromTitle;
        private bool _showingFlowchart;
        private int _gaeunAffection;
        private int _minyongAffection;
        private string _routeNotice;
        private RectTransform _escapeMenu;
        private bool _resumeSceneVideoAfterEscape;
        private CanvasGroup _routeCanvasGroup;
        private bool _inputSuspended;
        private VideoPlayer _sceneVideoPlayer;
        private AudioSource _sceneVideoAudioSource;
        private RenderTexture _sceneVideoTexture;
        private Text _sceneVideoStatusText;
        private AspectRatioFitter _sceneVideoAspectFitter;
        private RectTransform _sceneVideoControls;
        private string _sceneVideoSceneId;
        private bool _skippingSceneVideo;
        private bool _playingNarration;
        private Coroutine _sceneVideoSkipRoutine;
        private readonly HashSet<string> _completedMiniGameSceneIds = new HashSet<string>();
        private readonly Dictionary<string, Vector2Int> _miniGameAffectionDeltasBySceneId = new Dictionary<string, Vector2Int>();

        public event Action ExitRequested;
        public event Action<string> MiniGameRequested;
        public event Action GameplayStarted;
        public event Action FlowchartOpened;

        public void Begin(string sceneId, bool showFlowchart)
        {
            _root = GetComponent<RectTransform>();
            _routeCanvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            SetInputSuspended(false);
            LoadScenario();
            LoadUnlocks();
            UnlockScene(GetStartSceneId());
            _completedMiniGameSceneIds.Clear();
            _miniGameAffectionDeltasBySceneId.Clear();
            _visitedSceneIds.Clear();
            var startingGaeunAffection = _scenario.startingGaeunAffection != 0
                ? _scenario.startingGaeunAffection
                : _scenario.startingAffection;
            _gaeunAffection = Mathf.Max(0, startingGaeunAffection);
            _minyongAffection = Mathf.Max(0, _scenario.startingMinyongAffection);

            if (showFlowchart)
            {
                _flowchartFromTitle = true;
                ShowFlowchart();
                return;
            }

            GameplayStarted?.Invoke();
            ShowScene(string.IsNullOrWhiteSpace(sceneId) ? GetStartSceneId() : sceneId);
        }

        private void Update()
        {
            if (_inputSuspended)
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.f1Key.wasPressedThisFrame && _root != null && _scenario?.scenes != null)
            {
                HideEscapeMenu();
                UnlockAllScenes();
                ShowFlowchart();
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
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
            _visitedSceneIds.Add(scene.id);
            _flowchartFromTitle = false;
            _showingFlowchart = false;
            UnlockScene(scene.id);
            ClearChildren();

            if (TryPlaySceneVideo(scene))
            {
                return;
            }

            BuildBackground();
            BuildSceneInteraction(scene);
        }

        private void BuildSceneInteraction(VisualNovelRouteScene scene, bool overVideoFrame = false)
        {
            if (scene == null)
            {
                return;
            }

            if (TryAutoAdvanceScene(scene))
            {
                return;
            }

            if (HasMiniGameSlot(scene) &&
                !_completedMiniGameSceneIds.Contains(scene.id))
            {
                var requested = RequestMiniGame(scene.miniGame.kind);
                Debug.Assert(requested, $"{scene.id}: 미니게임 시작 이벤트가 연결되지 않았습니다.");
                return;
            }

            if (overVideoFrame)
            {
                if (IsEnding(scene))
                {
                    AddEndingReturnButton(scene);
                    return;
                }

                AddChoiceList(scene, true);
                return;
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
            titleOutline.effectDistance = new Vector2(3f, -3f);

            if (IsEnding(scene))
            {
                AddRouteNotice();
                AddEndingReturnButton(scene);
                return;
            }

            AddRouteNotice();
            AddChoiceList(scene);
        }

        private bool TryAutoAdvanceScene(VisualNovelRouteScene scene)
        {
            if (scene == null ||
                IsEnding(scene) ||
                HasMiniGameSlot(scene) ||
                scene.choices == null ||
                scene.choices.Length != 1)
            {
                return false;
            }

            var choice = scene.choices[0];
            if (choice == null ||
                string.IsNullOrWhiteSpace(choice.targetId) ||
                !_sceneById.ContainsKey(choice.targetId))
            {
                return false;
            }

            Choose(choice);
            return true;
        }

        private bool TryPlaySceneVideo(VisualNovelRouteScene scene)
        {
            var videoUrl = ResolveSceneVideoUrl(scene?.video);
            if (string.IsNullOrWhiteSpace(videoUrl))
            {
                return false;
            }

            _sceneVideoSceneId = scene.id;

            var videoBackground = WordSentenceClickUi.AddPanel("Route Video Background", _root, Color.black);
            videoBackground.raycastTarget = true;
            WordSentenceClickUi.Stretch(videoBackground.rectTransform, 0f, 0f, 0f, 0f);

            var videoRect = WordSentenceClickUi.AddRect("Route Video Image", _root);
            WordSentenceClickUi.Stretch(videoRect, 0f, 0f, 0f, 0f);
            var rawImage = videoRect.gameObject.AddComponent<RawImage>();
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;
            _sceneVideoAspectFitter = videoRect.gameObject.AddComponent<AspectRatioFitter>();
            _sceneVideoAspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _sceneVideoAspectFitter.aspectRatio = 16f / 9f;

            _sceneVideoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
            {
                name = "Route Scene Video Texture"
            };
            _sceneVideoTexture.Create();
            rawImage.texture = _sceneVideoTexture;

            var playerObject = new GameObject("Route Scene Video Player", typeof(VideoPlayer));
            playerObject.transform.SetParent(_root, false);
            _sceneVideoPlayer = playerObject.GetComponent<VideoPlayer>();
            _sceneVideoAudioSource = playerObject.AddComponent<AudioSource>();

            var videoAudioMixer = Resources.Load<AudioMixer>(VideoAudioMixerResourcePath);
            Debug.Assert(videoAudioMixer != null, $"{name}: 영상용 AudioMixer를 찾을 수 없습니다.");
            var videoAudioGroups = videoAudioMixer.FindMatchingGroups("Master");
            Debug.Assert(videoAudioGroups.Length > 0, $"{name}: 영상용 AudioMixer의 Master 그룹을 찾을 수 없습니다.");
            _sceneVideoAudioSource.outputAudioMixerGroup = videoAudioGroups[0];
            _sceneVideoAudioSource.playOnAwake = false;

            _sceneVideoPlayer.playOnAwake = false;
            _sceneVideoPlayer.source = VideoSource.Url;
            _sceneVideoPlayer.url = videoUrl;
            _sceneVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _sceneVideoPlayer.targetTexture = _sceneVideoTexture;
            _sceneVideoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _sceneVideoPlayer.controlledAudioTrackCount = 1;
            _sceneVideoPlayer.EnableAudioTrack(0, true);
            _sceneVideoPlayer.SetTargetAudioSource(0, _sceneVideoAudioSource);
            _sceneVideoPlayer.isLooping = false;
            _sceneVideoPlayer.prepareCompleted += HandleSceneVideoPrepared;
            _sceneVideoPlayer.loopPointReached += HandleSceneVideoEnded;
            _sceneVideoPlayer.errorReceived += HandleSceneVideoError;
            ApplySceneVideoVolume();

            var controlsObject = new GameObject("Route Video Controls", typeof(RectTransform));
            _sceneVideoControls = controlsObject.GetComponent<RectTransform>();
            _sceneVideoControls.SetParent(_root, false);
            WordSentenceClickUi.Stretch(_sceneVideoControls, 0f, 0f, 0f, 0f);

            _sceneVideoStatusText = WordSentenceClickUi.AddText(
                "Route Video Status",
                _sceneVideoControls,
                "영상 준비 중...",
                24,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            _sceneVideoStatusText.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(_sceneVideoStatusText.rectTransform, new Vector2(420f, 46f), new Vector2(0f, -440f));

            _sceneVideoPlayer.Prepare();
            return true;
        }

        private void HandleSceneVideoPrepared(VideoPlayer source)
        {
            if (source != _sceneVideoPlayer)
            {
                return;
            }

            if (_sceneVideoAspectFitter != null && source.width > 0 && source.height > 0)
            {
                _sceneVideoAspectFitter.aspectRatio = (float)source.width / source.height;
            }

            if (_sceneVideoStatusText != null)
            {
                _sceneVideoStatusText.text = string.Empty;
            }

            ApplySceneVideoVolume();
            source.Play();
        }

        private void HandleSceneVideoEnded(VideoPlayer source)
        {
            if (source == _sceneVideoPlayer)
            {
                CompleteSceneVideo();
            }
        }

        private void HandleSceneVideoError(VideoPlayer source, string message)
        {
            if (source != _sceneVideoPlayer)
            {
                return;
            }

            Debug.LogWarning($"Route video failed: {_sceneVideoSceneId} - {message}");
            CompleteSceneVideo();
        }

        private void CompleteSceneVideo()
        {
            var sceneId = _sceneVideoSceneId;
            if (string.IsNullOrWhiteSpace(sceneId) || !_sceneById.TryGetValue(sceneId, out var scene))
            {
                return;
            }

            _skippingSceneVideo = false;
            _sceneVideoSceneId = null;
            RemoveSceneVideoControls();
            StopSceneVideoPlayerKeepingFrame();

            if (TryPlayNarration(scene.narration, () => BuildSceneInteraction(scene, true)))
            {
                return;
            }

            BuildSceneInteraction(scene, true);
        }

        private bool TryPlayNarration(VisualNovelRouteNarration narration, Action completed)
        {
            if (!HasNarration(narration))
            {
                return false;
            }

            Debug.Assert(!_playingNarration, $"{name}: 내레이션 연출을 중복 실행하려고 했습니다.");
            if (_playingNarration)
            {
                return false;
            }

            StartCoroutine(PlayNarration(narration, completed));
            return true;
        }

        private IEnumerator PlayNarration(VisualNovelRouteNarration narration, Action completed)
        {
            _playingNarration = true;
            SetInputSuspended(true);

            var overlay = WordSentenceClickUi.AddRect("Route Narration", _root);
            WordSentenceClickUi.Stretch(overlay, 0f, 0f, 0f, 0f);

            var dimmer = WordSentenceClickUi.AddPanel(
                "Narration Dimmer",
                overlay,
                new Color(0f, 0f, 0f, 0f));
            WordSentenceClickUi.Stretch(dimmer.rectTransform, 0f, 0f, 0f, 0f);

            var copy = WordSentenceClickUi.AddText(
                "Narration Copy",
                overlay,
                string.Empty,
                42,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            copy.resizeTextForBestFit = false;
            copy.horizontalOverflow = HorizontalWrapMode.Wrap;
            copy.verticalOverflow = VerticalWrapMode.Overflow;
            WordSentenceClickUi.Center(copy.rectTransform, new Vector2(1500f, 300f), Vector2.zero);
            var copyGroup = copy.gameObject.AddComponent<CanvasGroup>();
            copyGroup.alpha = 0f;
            var shadow = copy.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(3f, -3f);

            yield return new WaitForSecondsRealtime(0.5f);

            var elapsed = 0f;
            while (elapsed < 1f)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsed);
                dimmer.color = new Color(0f, 0f, 0f, 0.62f * progress);
                yield return null;
            }

            if (narration.lines != null)
            {
                for (var i = 0; i < narration.lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(narration.lines[i]))
                    {
                        continue;
                    }

                    copy.text = narration.lines[i].Trim();
                    copy.fontSize = 42;
                    copy.color = Color.white;
                    yield return FadeNarrationCopy(copyGroup, 0f, 1f, 0.5f);
                    yield return new WaitForSecondsRealtime(2.5f);
                    yield return FadeNarrationCopy(copyGroup, 1f, 0f, 0.45f);
                }
            }

            if (!string.IsNullOrWhiteSpace(narration.title))
            {
                copy.text = narration.title.Trim();
                copy.fontSize = 54;
                copy.color = new Color(1f, 0.74f, 0.82f, 1f);
                yield return FadeNarrationCopy(copyGroup, 0f, 1f, 0.4f);
                yield return new WaitForSecondsRealtime(2f);
                yield return FadeNarrationCopy(copyGroup, 1f, 0f, 0.35f);
            }

            yield return new WaitForSecondsRealtime(0.5f);
            Destroy(overlay.gameObject);
            _playingNarration = false;
            SetInputSuspended(false);
            completed?.Invoke();
        }

        private static IEnumerator FadeNarrationCopy(
            CanvasGroup group,
            float from,
            float to,
            float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            group.alpha = to;
        }

        private static bool HasNarration(VisualNovelRouteNarration narration)
        {
            if (narration == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(narration.title))
            {
                return true;
            }

            if (narration.lines == null)
            {
                return false;
            }

            for (var i = 0; i < narration.lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(narration.lines[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ResolveSceneVideoUrl(string video)
        {
            if (string.IsNullOrWhiteSpace(video))
            {
                return null;
            }

            var fileName = video.Trim();
            if (!fileName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".mp4";
            }

            var candidates = new[]
            {
                Path.Combine(Application.dataPath, "video", fileName),
                Path.Combine(Application.streamingAssetsPath, "video", fileName)
            };

            for (var i = 0; i < candidates.Length; i++)
            {
                var path = candidates[i];
                if (File.Exists(path))
                {
                    return new Uri(path).AbsoluteUri;
                }
            }

            var stem = Path.GetFileNameWithoutExtension(fileName);
            if (!stem.EndsWith("_자막", StringComparison.Ordinal))
            {
                return ResolveSceneVideoUrl(stem + "_자막.mp4");
            }

            return null;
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

        private void AddChoiceList(VisualNovelRouteScene scene, bool buttonsOnly = false)
        {
            if (scene.choices == null || scene.choices.Length == 0)
            {
                return;
            }

            if (!buttonsOnly)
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
                    new Vector2(0f, ChoiceStartY - (choiceIndex + 1) * ChoiceGap),
                    PickChoiceColor(choiceIndex),
                    () => Choose(choice));
            }
        }

        private static string BuildChoiceLabel(int choiceIndex, VisualNovelRouteChoice choice)
        {
            return $"{choiceIndex + 1}. {choice.label}";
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

            ApplyAffection(choice.GetGaeunAffectionDelta(), choice.minyongAffectionDelta);
            var targetId = ResolveChoiceTarget(choice);
            if (string.IsNullOrWhiteSpace(targetId) || !_sceneById.ContainsKey(targetId))
            {
                Debug.LogWarning($"Route target was not found: {targetId}");
                return;
            }

            UnlockScene(targetId);
            if (TryPlayNarration(choice.narration, () => EnterScene(targetId)))
            {
                return;
            }

            EnterScene(targetId);
        }

        private void EnterScene(string targetId)
        {
            if (_sceneById.TryGetValue(targetId, out var targetScene) &&
                HasMiniGameSlot(targetScene) &&
                string.IsNullOrWhiteSpace(targetScene.video) &&
                _sceneVideoTexture != null)
            {
                ShowSceneOverCurrentVideoFrame(targetScene);
                return;
            }

            ShowScene(targetId);
        }

        private void ShowSceneOverCurrentVideoFrame(VisualNovelRouteScene scene)
        {
            if (scene == null)
            {
                return;
            }

            _currentSceneId = scene.id;
            _visitedSceneIds.Add(scene.id);
            _flowchartFromTitle = false;
            _showingFlowchart = false;
            ClearRouteOverlaysKeepingVideoFrame();
            BuildSceneInteraction(scene, true);
        }

        private void ClearRouteOverlaysKeepingVideoFrame()
        {
            RemoveSceneVideoControls();
            _escapeMenu = null;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "Route Video Background" ||
                    child.name == "Route Video Image")
                {
                    continue;
                }

                Destroy(child.gameObject);
            }
        }

        private string ResolveChoiceTarget(VisualNovelRouteChoice choice)
        {
            if (_gaeunAffection == 0 &&
                !string.IsNullOrWhiteSpace(choice.zeroGaeunAffectionTargetId))
            {
                Debug.Assert(
                    _sceneById.ContainsKey(choice.zeroGaeunAffectionTargetId),
                    $"{choice.label}: 최저 호감도 분기 '{choice.zeroGaeunAffectionTargetId}'을 찾을 수 없습니다.");
                return choice.zeroGaeunAffectionTargetId;
            }

            if (!string.IsNullOrWhiteSpace(choice.requiredVisitedSceneId))
            {
                Debug.Assert(
                    _sceneById.ContainsKey(choice.requiredVisitedSceneId),
                    $"{choice.label}: 필수 방문 장면 '{choice.requiredVisitedSceneId}'을 찾을 수 없습니다.");

                if (!_visitedSceneIds.Contains(choice.requiredVisitedSceneId) &&
                    !string.IsNullOrWhiteSpace(choice.fallbackTargetId))
                {
                    Debug.Log(
                        $"{name}: '{choice.requiredVisitedSceneId}' 장면을 방문하지 않아 " +
                        $"'{choice.fallbackTargetId}' 분기로 이동합니다.",
                        this);
                    return choice.fallbackTargetId;
                }
            }

            var minGaeunAffection = choice.GetMinGaeunAffection();
            var minMinyongAffection = Mathf.Max(0, choice.minMinyongAffection);
            if ((minGaeunAffection > 0 || minMinyongAffection > 0) &&
                (_gaeunAffection < minGaeunAffection || _minyongAffection < minMinyongAffection) &&
                !string.IsNullOrWhiteSpace(choice.fallbackTargetId))
            {
                _routeNotice = "아직 이 선택으로 이어질 만큼 마음이 닿지 않았습니다.";
                return choice.fallbackTargetId;
            }

            return choice.targetId;
        }

        private void ApplyAffection(int gaeunDelta, int minyongDelta)
        {
            if (gaeunDelta == 0 && minyongDelta == 0)
            {
                return;
            }

            _gaeunAffection = Mathf.Max(0, _gaeunAffection + gaeunDelta);
            _minyongAffection = Mathf.Max(0, _minyongAffection + minyongDelta);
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
            var slot = scene.miniGame;
            var success = IsSuccessResultKey(resultKey);
            var resultTarget = FindMiniGameResultTarget(slot, resultKey);
            var gaeunDelta =
                (success ? slot.GetSuccessGaeunAffectionDelta() : slot.GetFailureGaeunAffectionDelta()) +
                (resultTarget?.GetGaeunAffectionDelta() ?? 0);
            var minyongDelta =
                (success ? slot.successMinyongAffectionDelta : slot.failureMinyongAffectionDelta) +
                (resultTarget?.minyongAffectionDelta ?? 0);
            ApplyAffection(gaeunDelta, minyongDelta);
            _miniGameAffectionDeltasBySceneId[_currentSceneId] = new Vector2Int(gaeunDelta, minyongDelta);

            var targetId = ResolveMiniGameTarget(slot, resultTarget, success);
            if (!string.IsNullOrWhiteSpace(targetId) && _sceneById.ContainsKey(targetId))
            {
                UnlockScene(targetId);
                var narration = resultTarget?.narration;
                if (!TryPlayNarration(narration, () => EnterScene(targetId)))
                {
                    EnterScene(targetId);
                }
            }
        }

        private static VisualNovelRouteResultTarget FindMiniGameResultTarget(VisualNovelRouteMiniGame slot, string resultKey)
        {
            if (slot?.resultTargets != null && !string.IsNullOrWhiteSpace(resultKey))
            {
                for (var i = 0; i < slot.resultTargets.Length; i++)
                {
                    var resultTarget = slot.resultTargets[i];
                    if (resultTarget == null ||
                        string.IsNullOrWhiteSpace(resultTarget.resultKey) ||
                        string.IsNullOrWhiteSpace(resultTarget.targetId))
                    {
                        continue;
                    }

                    if (string.Equals(resultTarget.resultKey.Trim(), resultKey.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return resultTarget;
                    }
                }
            }

            return null;
        }

        private static string ResolveMiniGameTarget(VisualNovelRouteMiniGame slot, VisualNovelRouteResultTarget resultTarget, bool success)
        {
            if (!string.IsNullOrWhiteSpace(resultTarget?.targetId))
            {
                return resultTarget.targetId;
            }

            return success ? slot?.successTargetId : slot?.failureTargetId;
        }

        private static bool IsSuccessResultKey(string resultKey)
        {
            if (string.IsNullOrWhiteSpace(resultKey))
            {
                return false;
            }

            var key = resultKey.ToLowerInvariant();
            const string lovePrefix = "love_shout_";
            if (key.StartsWith(lovePrefix, StringComparison.Ordinal))
            {
                var valueText = key.Substring(lovePrefix.Length);
                return float.TryParse(
                    valueText,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out _);
            }

            return !key.Contains("failure") &&
                   !key.Contains("fail") &&
                   !key.Contains("no_mic") &&
                   !key.Contains("closed");
        }

        public void SetInputSuspended(bool suspended)
        {
            _inputSuspended = suspended;

            if (_routeCanvasGroup != null)
            {
                _routeCanvasGroup.interactable = !suspended;
                _routeCanvasGroup.blocksRaycasts = !suspended;
            }

            if (suspended)
            {
                HideEscapeMenu();
            }
        }

        public void OpenFlowchart()
        {
            if (_inputSuspended)
            {
                return;
            }

            _flowchartFromTitle = false;
            HideEscapeMenu(false);
            ShowFlowchart();
        }

        private bool RequestMiniGame(string miniGameKind)
        {
            if (string.IsNullOrWhiteSpace(miniGameKind))
            {
                return false;
            }

            HideEscapeMenu();
            var handler = MiniGameRequested;
            if (handler == null)
            {
                return false;
            }

            handler(miniGameKind.Trim());
            return true;
        }

        private void ShowFlowchart()
        {
            _showingFlowchart = true;
            FlowchartOpened?.Invoke();
            ClearChildren();
            BuildBackground();
            var visibleSceneIds = BuildFlowVisibleSceneIds();
            var layout = BuildFlowLayout(visibleSceneIds);
            var viewport = AddFlowViewport();
            var content = AddFlowContent(viewport, layout);
            DrawFlowLines(content, visibleSceneIds, layout);
            DrawFlowNodes(content, visibleSceneIds, layout);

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

            AddMenuButton(
                _root,
                "Flowchart Unlock All Button",
                "전체 해금",
                new Vector2(650f, 420f),
                () =>
                {
                    UnlockAllScenes();
                    ShowFlowchart();
                });

            AddMenuButton(
                _root,
                "Flowchart Reset Button",
                "초기화",
                new Vector2(-650f, 420f),
                () =>
                {
                    ResetRouteProgress();
                    ShowFlowchart();
                });
        }

        private RectTransform AddFlowViewport()
        {
            var image = WordSentenceClickUi.AddPanel("Flowchart Viewport", _root, new Color(1f, 1f, 1f, 0f));
            image.raycastTarget = true;
            var viewport = image.rectTransform;
            WordSentenceClickUi.Center(viewport, new Vector2(FlowViewportWidth, FlowViewportHeight), new Vector2(0f, -78f));

            viewport.gameObject.AddComponent<RectMask2D>();
            return viewport;
        }

        private RectTransform AddFlowContent(RectTransform viewport, FlowLayout layout)
        {
            var content = WordSentenceClickUi.AddRect("Flowchart Tree", viewport);
            WordSentenceClickUi.Center(content, new Vector2(layout.ContentWidth, layout.ContentHeight), Vector2.zero);

            content.anchoredPosition = new Vector2(layout.InitialOffsetX, 0f);

            var pan = viewport.gameObject.AddComponent<VisualNovelFlowchartPan>();
            pan.Configure(content, layout.MinContentOffsetX, layout.MaxContentOffsetX, 0f);
            return content;
        }

        private FlowLayout BuildFlowLayout(HashSet<string> visibleSceneIds)
        {
            var visibleScenes = new List<VisualNovelRouteScene>();
            var columns = new List<float>();

            foreach (var scene in _scenario.scenes)
            {
                if (scene == null || !visibleSceneIds.Contains(scene.id))
                {
                    continue;
                }

                visibleScenes.Add(scene);
                AddFlowColumn(columns, scene.flowX);
            }

            columns.Sort();
            var layout = new FlowLayout
            {
                ContentWidth = FlowViewportWidth,
                ContentHeight = FlowViewportHeight
            };

            if (visibleScenes.Count == 0 || columns.Count == 0)
            {
                return layout;
            }

            var rawPositions = new Dictionary<string, Vector2>();
            var columnCenter = (columns.Count - 1) * 0.5f;
            var minY = 0f;
            var maxY = 0f;
            var hasY = false;
            for (var i = 0; i < visibleScenes.Count; i++)
            {
                var scene = visibleScenes[i];
                var columnIndex = FindFlowColumnIndex(columns, scene.flowX);
                var position = new Vector2(
                    (columnIndex - columnCenter) * FlowColumnGap,
                    RoundFlowRow(scene.flowY) * FlowRowGap);
                rawPositions[scene.id] = position;

                if (!hasY)
                {
                    minY = position.y;
                    maxY = position.y;
                    hasY = true;
                    continue;
                }

                minY = Mathf.Min(minY, position.y);
                maxY = Mathf.Max(maxY, position.y);
            }

            var yCenter = (minY + maxY) * 0.5f;
            var verticalScale = CalculateFlowVerticalFitScale(minY, maxY);
            var minX = 0f;
            var maxX = 0f;
            var hasX = false;
            foreach (var scene in visibleScenes)
            {
                var rawPosition = rawPositions[scene.id];
                var position = new Vector2(rawPosition.x, (rawPosition.y - yCenter) * verticalScale);
                layout.Positions[scene.id] = position;

                if (!hasX)
                {
                    minX = position.x;
                    maxX = position.x;
                    hasX = true;
                    continue;
                }

                minX = Mathf.Min(minX, position.x);
                maxX = Mathf.Max(maxX, position.x);
            }

            var graphLeft = minX - FlowNodeWidth * 0.5f;
            var graphRight = maxX + FlowNodeWidth * 0.5f;
            var graphWidth = graphRight - graphLeft;
            layout.ContentWidth = Mathf.Max(FlowViewportWidth, graphWidth + FlowScrollEdgeMargin * 2f);

            var focusId = !string.IsNullOrWhiteSpace(_currentSceneId) ? _currentSceneId : GetStartSceneId();
            if (graphWidth <= FlowViewportWidth - FlowScrollEdgeMargin * 2f)
            {
                var centeredOffset = -(graphLeft + graphRight) * 0.5f;
                layout.MinContentOffsetX = centeredOffset;
                layout.MaxContentOffsetX = centeredOffset;
                layout.InitialOffsetX = centeredOffset;
                return layout;
            }

            layout.MinContentOffsetX = FlowViewportWidth * 0.5f - FlowScrollEdgeMargin - graphRight;
            layout.MaxContentOffsetX = -FlowViewportWidth * 0.5f + FlowScrollEdgeMargin - graphLeft;
            layout.InitialOffsetX = layout.Positions.TryGetValue(focusId, out var focusPosition)
                ? Mathf.Clamp(-focusPosition.x, layout.MinContentOffsetX, layout.MaxContentOffsetX)
                : Mathf.Clamp(0f, layout.MinContentOffsetX, layout.MaxContentOffsetX);
            return layout;
        }

        private static void AddFlowColumn(List<float> columns, float flowX)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                if (Mathf.Abs(columns[i] - flowX) <= FlowColumnMergeThreshold)
                {
                    return;
                }
            }

            columns.Add(flowX);
        }

        private static int FindFlowColumnIndex(List<float> columns, float flowX)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                if (Mathf.Abs(columns[i] - flowX) <= FlowColumnMergeThreshold)
                {
                    return i;
                }
            }

            return 0;
        }

        private static int RoundFlowRow(float flowY)
        {
            if (Mathf.Approximately(flowY, 0f))
            {
                return 0;
            }

            var scaled = flowY / FlowRowSourceStep;
            return scaled > 0f
                ? Mathf.FloorToInt(scaled + 0.5f)
                : Mathf.CeilToInt(scaled - 0.5f);
        }

        private static float CalculateFlowVerticalFitScale(float minY, float maxY)
        {
            var range = maxY - minY;
            if (range <= 0f)
            {
                return 1f;
            }

            var availableRange = FlowViewportHeight - FlowNodeHeight - FlowVerticalEdgeMargin * 2f;
            return Mathf.Min(1f, availableRange / range);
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
                if (!_sceneById.TryGetValue(sceneId, out var scene))
                {
                    continue;
                }

                foreach (var targetId in GetSceneTargetIds(scene))
                {
                    if (_sceneById.ContainsKey(targetId))
                    {
                        visibleSceneIds.Add(targetId);
                    }
                }
            }

            return visibleSceneIds;
        }

        private void DrawFlowLines(RectTransform content, HashSet<string> visibleSceneIds, FlowLayout layout)
        {
            var drawn = new HashSet<string>();
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null ||
                    !_unlockedSceneIds.Contains(scene.id) ||
                    !visibleSceneIds.Contains(scene.id))
                {
                    continue;
                }

                if (!layout.Positions.TryGetValue(scene.id, out var from))
                {
                    continue;
                }

                foreach (var targetId in GetSceneTargetIds(scene))
                {
                    if (string.IsNullOrWhiteSpace(targetId) ||
                        !_sceneById.ContainsKey(targetId) ||
                        !visibleSceneIds.Contains(targetId) ||
                        !layout.Positions.TryGetValue(targetId, out var to))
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
                    AddFlowConnector(content, from, to, color);
                }
            }
        }

        private IEnumerable<string> GetSceneTargetIds(VisualNovelRouteScene scene)
        {
            if (scene == null)
            {
                yield break;
            }

            if (scene.choices != null)
            {
                for (var i = 0; i < scene.choices.Length; i++)
                {
                    var choice = scene.choices[i];
                    if (choice == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(choice.targetId))
                    {
                        yield return choice.targetId;
                    }

                    if (!string.IsNullOrWhiteSpace(choice.fallbackTargetId))
                    {
                        yield return choice.fallbackTargetId;
                    }

                    if (!string.IsNullOrWhiteSpace(choice.zeroGaeunAffectionTargetId))
                    {
                        yield return choice.zeroGaeunAffectionTargetId;
                    }
                }
            }

            if (scene.miniGame == null)
            {
                yield break;
            }

            if (!string.IsNullOrWhiteSpace(scene.miniGame.successTargetId))
            {
                yield return scene.miniGame.successTargetId;
            }

            if (!string.IsNullOrWhiteSpace(scene.miniGame.failureTargetId))
            {
                yield return scene.miniGame.failureTargetId;
            }

            if (scene.miniGame.resultTargets == null)
            {
                yield break;
            }

            for (var i = 0; i < scene.miniGame.resultTargets.Length; i++)
            {
                var resultTarget = scene.miniGame.resultTargets[i];
                if (!string.IsNullOrWhiteSpace(resultTarget?.targetId))
                {
                    yield return resultTarget.targetId;
                }
            }
        }

        private void DrawFlowNodes(RectTransform content, HashSet<string> visibleSceneIds, FlowLayout layout)
        {
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null ||
                    !visibleSceneIds.Contains(scene.id) ||
                    !layout.Positions.TryGetValue(scene.id, out var position))
                {
                    continue;
                }

                var unlocked = _unlockedSceneIds.Contains(scene.id);
                var isMiniGame = HasMiniGameSlot(scene);
                var color = unlocked
                    ? isMiniGame ? AccentPink : GetSceneTitleColor(scene)
                    : LockedColor;
                var node = WordSentenceClickUi.AddPillPanel("Flow Node " + scene.id, content, color);
                var rect = node.rectTransform;
                WordSentenceClickUi.Center(rect, new Vector2(FlowNodeWidth, FlowNodeHeight), position);
                node.raycastTarget = unlocked;
                var outline = node.gameObject.AddComponent<Outline>();
                outline.effectColor = unlocked ? Color.white : BorderColor;
                outline.effectDistance = unlocked ? new Vector2(3f, -3f) : new Vector2(2f, -2f);

                var text = WordSentenceClickUi.AddText(
                    "Flow Node Text",
                    rect,
                    unlocked ? scene.title : "잠김",
                    22,
                    TextAnchor.MiddleCenter,
                    unlocked ? Color.white : SoftText,
                    FontStyle.Bold);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 14;
                text.resizeTextMaxSize = 22;
                WordSentenceClickUi.Stretch(text.rectTransform, 18f, 18f, 10f, 10f);

                if (!unlocked)
                {
                    continue;
                }

                WordSentenceClickUi.AddPressFeedback(rect);
                AddClick(rect, () => OpenSceneFromFlowchart(scene.id));
            }
        }

        private void OpenSceneFromFlowchart(string sceneId)
        {
            if (string.IsNullOrWhiteSpace(sceneId) ||
                !_sceneById.TryGetValue(sceneId, out var scene))
            {
                return;
            }

            if (HasMiniGameSlot(scene))
            {
                _completedMiniGameSceneIds.Remove(scene.id);
                if (_miniGameAffectionDeltasBySceneId.TryGetValue(scene.id, out var previousDelta))
                {
                    ApplyAffection(-previousDelta.x, -previousDelta.y);
                    _miniGameAffectionDeltasBySceneId.Remove(scene.id);
                }
            }

            GameplayStarted?.Invoke();
            ShowScene(scene.id);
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

            _resumeSceneVideoAfterEscape = _sceneVideoPlayer != null &&
                                           _sceneVideoPlayer.isPlaying &&
                                           !_skippingSceneVideo;
            if (_resumeSceneVideoAfterEscape)
            {
                _sceneVideoPlayer.Pause();
            }

            var overlay = WordSentenceClickUi.AddPanel("Route Escape Menu Overlay", _root, EscapeOverlay);
            overlay.raycastTarget = true;
            _escapeMenu = overlay.rectTransform;
            WordSentenceClickUi.Stretch(_escapeMenu, 0f, 0f, 0f, 0f);
            AddClick(_escapeMenu, () => HideEscapeMenu());

            var panel = MiniGameUi.AddPanel("Route Escape Menu Panel", _escapeMenu, EscapeSurface, true);
            panel.raycastTarget = false;
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(860f, 720f), Vector2.zero);
            var panelBorder = MiniGameUi.AddRoundedBorder("Route Escape Menu Border", panel.transform, EscapeBorder);
            panelBorder.raycastTarget = false;
            MiniGameUi.Stretch(panelBorder.rectTransform, 0f, 0f, 0f, 0f);

            var title = MiniGameUi.AddLogoText(
                "Route Escape Menu Title",
                panel.rectTransform,
                "일시정지",
                44,
                TextAnchor.MiddleCenter);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(520f, 54f), new Vector2(0f, 314f));

            var closeHint = MiniGameUi.AddText(
                "Route Escape Menu Close Hint",
                panel.rectTransform,
                "ESC를 다시 누르거나 바깥 영역을 누르면 계속합니다",
                20,
                TextAnchor.MiddleCenter,
                EscapeMuted);
            closeHint.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(closeHint.rectTransform, new Vector2(620f, 28f), new Vector2(0f, 264f));

            AddEscapeVolumeControls(panel.rectTransform);

            var y = -110f;
            const float buttonGap = 66f;
            AddEscapeMenuButton(panel.rectTransform, "Route Menu Title Button", "타이틀로", new Vector2(0f, y), () =>
            {
                HideEscapeMenu(false);
                ReturnToTitle();
            });
            y -= buttonGap;

            if (_showingFlowchart)
            {
                if (!_flowchartFromTitle && !string.IsNullOrWhiteSpace(_currentSceneId))
                {
                    AddEscapeMenuButton(panel.rectTransform, "Route Menu Back Button", "장면으로 돌아가기", new Vector2(0f, y), () =>
                    {
                        HideEscapeMenu();
                        ShowScene(_currentSceneId);
                    });
                    y -= buttonGap;
                }
            }
            else
            {
                AddEscapeMenuButton(panel.rectTransform, "Route Menu Flowchart Button", "흐름도", new Vector2(0f, y), () =>
                {
                    _flowchartFromTitle = false;
                    HideEscapeMenu(false);
                    ShowFlowchart();
                });
                y -= buttonGap;

                if (CanSkipCurrentScene())
                {
                    AddEscapeMenuButton(panel.rectTransform, "Route Menu Skip Button", "장면 넘기기", new Vector2(0f, y), SkipCurrentScene);
                    y -= buttonGap;
                }
            }

            AddEscapeMenuButton(panel.rectTransform, "Route Menu Close Button", "계속하기", new Vector2(0f, y), () => HideEscapeMenu());
        }

        private void AddEscapeVolumeControls(RectTransform parent)
        {
            var label = WordSentenceClickUi.AddText(
                "Route Escape Sound Settings Label",
                parent,
                "환경설정",
                28,
                TextAnchor.MiddleCenter,
                EscapeInk,
                FontStyle.Bold);
            label.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(label.rectTransform, new Vector2(520f, 36f), new Vector2(0f, 222f));

            AddEscapeVolumeControl(
                parent,
                "영상 소리",
                new Vector2(0f, 150f),
                () => WordSentenceClickAudioSettings.VideoVolume,
                WordSentenceClickAudioSettings.SetVideoVolume);
            AddEscapeVolumeControl(
                parent,
                "배경음악 소리",
                new Vector2(0f, 66f),
                () => WordSentenceClickAudioSettings.BgmVolume,
                WordSentenceClickAudioSettings.SetBgmVolume);
            AddEscapeVolumeControl(
                parent,
                "효과음 소리",
                new Vector2(0f, -18f),
                () => WordSentenceClickAudioSettings.SfxVolume,
                WordSentenceClickAudioSettings.SetSfxVolume);
        }

        private void AddEscapeVolumeControl(
            RectTransform parent,
            string label,
            Vector2 offset,
            Func<float> getter,
            Action<float> setter)
        {
            var row = WordSentenceClickUi.AddRect("Route Escape " + label + " Row", parent);
            WordSentenceClickUi.Center(row, new Vector2(700f, 64f), offset);

            var labelText = WordSentenceClickUi.AddText(
                "Route Escape " + label + " Label",
                row,
                label,
                23,
                TextAnchor.MiddleLeft,
                EscapeInk,
                FontStyle.Bold);
            labelText.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(labelText.rectTransform, new Vector2(190f, 44f), new Vector2(-252f, 0f));

            var sliderRoot = WordSentenceClickUi.AddRect("Route Escape " + label + " Slider", row);
            WordSentenceClickUi.Center(sliderRoot, new Vector2(340f, 40f), new Vector2(22f, 0f));

            var track = WordSentenceClickUi.AddPillPanel("Route Escape " + label + " Slider Track", sliderRoot, MiniGameUi.SoftPink);
            WordSentenceClickUi.Center(track.rectTransform, new Vector2(340f, 14f), Vector2.zero);

            var fillArea = WordSentenceClickUi.AddRect("Route Escape " + label + " Slider Fill Area", sliderRoot);
            WordSentenceClickUi.Stretch(fillArea, 8f, 8f, 13f, 13f);

            var fill = WordSentenceClickUi.AddPillPanel("Route Escape " + label + " Slider Fill", fillArea, MiniGameUi.MainPink);
            WordSentenceClickUi.Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);

            var handleArea = WordSentenceClickUi.AddRect("Route Escape " + label + " Slider Handle Area", sliderRoot);
            WordSentenceClickUi.Stretch(handleArea, 8f, 8f, 0f, 0f);

            var handle = WordSentenceClickUi.AddCircle("Route Escape " + label + " Slider Handle", handleArea, MiniGameUi.DeepPink);
            handle.raycastTarget = true;
            WordSentenceClickUi.Center(handle.rectTransform, new Vector2(32f, 32f), Vector2.zero);

            var slider = sliderRoot.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            var inputImage = MiniGameUi.AddPanel("Route Escape " + label + " Number Box", row, EscapeSurface, true);
            inputImage.raycastTarget = true;
            WordSentenceClickUi.Center(inputImage.rectTransform, new Vector2(92f, 46f), new Vector2(292f, 0f));
            var inputBorder = MiniGameUi.AddRoundedBorder("Route Escape " + label + " Number Border", inputImage.transform, EscapeBorder);
            inputBorder.raycastTarget = false;
            MiniGameUi.Stretch(inputBorder.rectTransform, 0f, 0f, 0f, 0f);

            var inputText = WordSentenceClickUi.AddText(
                "Route Escape " + label + " Number Text",
                inputImage.rectTransform,
                string.Empty,
                23,
                TextAnchor.MiddleCenter,
                EscapeInk,
                FontStyle.Bold);
            inputText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(inputText.rectTransform, 10f, 10f, 4f, 4f);

            var input = inputImage.gameObject.AddComponent<InputField>();
            input.textComponent = inputText;
            input.contentType = InputField.ContentType.IntegerNumber;
            input.characterLimit = 3;
            input.targetGraphic = inputImage;

            var updating = false;
            void SetPercent(float percent)
            {
                var rounded = Mathf.Clamp(Mathf.RoundToInt(percent), 0, 100);
                updating = true;
                slider.value = rounded;
                input.text = rounded.ToString();
                setter(rounded / 100f);
                updating = false;
            }

            slider.onValueChanged.AddListener(value =>
            {
                if (!updating)
                {
                    SetPercent(value);
                }
            });

            input.onEndEdit.AddListener(value =>
            {
                if (updating)
                {
                    return;
                }

                if (!int.TryParse(value, out var percent))
                {
                    percent = Mathf.RoundToInt(getter() * 100f);
                }

                SetPercent(percent);
            });

            SetPercent(getter() * 100f);
        }

        private bool CanSkipCurrentScene()
        {
            return !_showingFlowchart &&
                   !_skippingSceneVideo &&
                   !string.IsNullOrWhiteSpace(_sceneVideoSceneId) &&
                   _sceneVideoPlayer != null;
        }

        private void SkipCurrentScene()
        {
            if (!CanSkipCurrentScene())
            {
                HideEscapeMenu();
                return;
            }

            HideEscapeMenu(false);
            if (_sceneVideoSkipRoutine == null)
            {
                _skippingSceneVideo = true;
                if (_sceneVideoStatusText != null)
                {
                    _sceneVideoStatusText.text = "마지막 장면으로 이동 중...";
                }

                _sceneVideoSkipRoutine = StartCoroutine(SkipCurrentSceneRoutine());
            }
        }

        private IEnumerator SkipCurrentSceneRoutine()
        {
            var player = _sceneVideoPlayer;
            if (player == null)
            {
                _skippingSceneVideo = false;
                _sceneVideoSkipRoutine = null;
                yield break;
            }

            player.loopPointReached -= HandleSceneVideoEnded;
            if (!player.isPrepared)
            {
                var waitUntil = Time.realtimeSinceStartup + 2f;
                while (player == _sceneVideoPlayer &&
                       !player.isPrepared &&
                       Time.realtimeSinceStartup < waitUntil)
                {
                    yield return null;
                }
            }

            if (player == _sceneVideoPlayer && player.isPrepared)
            {
                if (player.isPlaying)
                {
                    player.Pause();
                }

                var seekCompleted = false;
                void HandleSkipSeekCompleted(VideoPlayer source)
                {
                    if (source == player)
                    {
                        seekCompleted = true;
                    }
                }

                player.seekCompleted += HandleSkipSeekCompleted;
                if (player.canSetTime)
                {
                    player.time = GetSceneVideoEndSeekTime(player);
                }
                else if (player.frameCount > 1)
                {
                    player.frame = (long)Math.Min(player.frameCount - 1, long.MaxValue);
                }

                var waitUntil = Time.realtimeSinceStartup + 1f;
                while (player == _sceneVideoPlayer &&
                       !seekCompleted &&
                       Time.realtimeSinceStartup < waitUntil)
                {
                    yield return null;
                }

                player.seekCompleted -= HandleSkipSeekCompleted;
                if (player == _sceneVideoPlayer)
                {
                    if (player.canStep)
                    {
                        player.StepForward();
                        yield return new WaitForEndOfFrame();
                    }
                    else
                    {
                        player.Play();
                        var renderUntil = Time.realtimeSinceStartup + 0.12f;
                        while (player == _sceneVideoPlayer &&
                               Time.realtimeSinceStartup < renderUntil)
                        {
                            yield return null;
                        }
                    }

                    if (player == _sceneVideoPlayer && player.isPlaying)
                    {
                        player.Pause();
                    }

                    yield return new WaitForEndOfFrame();
                }
            }

            var shouldComplete = player == _sceneVideoPlayer;
            _sceneVideoSkipRoutine = null;
            if (shouldComplete)
            {
                CompleteSceneVideo();
            }
            else
            {
                _skippingSceneVideo = false;
            }
        }

        private static double GetSceneVideoEndSeekTime(VideoPlayer player)
        {
            var frameRate = player != null && player.frameRate > 1.0
                ? player.frameRate
                : 30.0;
            var endFrameOffsetSeconds = 1.0 / frameRate;
            if (player == null ||
                double.IsNaN(player.length) ||
                double.IsInfinity(player.length) ||
                player.length <= endFrameOffsetSeconds)
            {
                return 0.0;
            }

            return Math.Max(0.0, player.length - endFrameOffsetSeconds);
        }

        private void HideEscapeMenu(bool resumeSceneVideo = true)
        {
            if (_escapeMenu == null)
            {
                return;
            }

            Destroy(_escapeMenu.gameObject);
            _escapeMenu = null;

            if (resumeSceneVideo &&
                _resumeSceneVideoAfterEscape &&
                _sceneVideoPlayer != null &&
                _sceneVideoPlayer.isPrepared &&
                !_skippingSceneVideo)
            {
                _sceneVideoPlayer.Play();
            }

            _resumeSceneVideoAfterEscape = false;
        }

        private RectTransform AddEscapeMenuButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 offset,
            Action onClick)
        {
            var button = MiniGameUi.AddButton(name, parent, label, 27, MiniGameUi.Button, EscapeInk);
            WordSentenceClickUi.Center(button.GetComponent<RectTransform>(), new Vector2(322f, 58f), offset);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
            WordSentenceClickUi.AddPressFeedback(button.GetComponent<RectTransform>());
            return button.GetComponent<RectTransform>();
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
            return AddRouteButton(_root, name, label, offset, color, onClick);
        }

        private RectTransform AddRouteButton(RectTransform parent, string name, string label, Vector2 offset, Color color, Action onClick)
        {
            var shadow = WordSentenceClickUi.AddPillPanel(name + " Shadow", parent, new Color(0.79f, 0.09f, 0.33f, 0.12f));
            WordSentenceClickUi.Center(shadow.rectTransform, new Vector2(780f, 72f), offset + new Vector2(0f, -8f));

            var buttonImage = WordSentenceClickUi.AddPillPanel(name, parent, color);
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

        private static void AddFlowConnector(RectTransform parent, Vector2 from, Vector2 to, Color color)
        {
            var direction = to.x >= from.x ? 1f : -1f;
            var start = new Vector2(from.x + FlowNodeWidth * 0.5f * direction, from.y);
            var end = new Vector2(to.x - FlowNodeWidth * 0.5f * direction, to.y);
            var horizontalGap = Mathf.Abs(end.x - start.x);
            if (Mathf.Abs(end.y - start.y) < 0.5f ||
                horizontalGap <= FlowConnectorStemLength * 1.5f)
            {
                AddLineSegment(parent, start, end, color);
                return;
            }

            var jointX = start.x + FlowConnectorStemLength * direction;
            var firstJoint = new Vector2(jointX, start.y);
            var secondJoint = new Vector2(jointX, end.y);
            AddLineSegment(parent, start, firstJoint, color);
            AddLineSegment(parent, firstJoint, secondJoint, color);
            AddLineSegment(parent, secondJoint, end, color);
        }

        private static void AddLineSegment(RectTransform parent, Vector2 from, Vector2 to, Color color)
        {
            var delta = to - from;
            var length = Mathf.Max(1f, delta.magnitude);
            var image = WordSentenceClickUi.AddPanel("Flow Line", parent, color);
            image.raycastTarget = false;
            var rect = image.rectTransform;
            WordSentenceClickUi.Center(rect, new Vector2(length, FlowLineThickness), (from + to) * 0.5f);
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

        private void UnlockAllScenes()
        {
            if (_scenario?.scenes == null)
            {
                return;
            }

            var changed = false;
            foreach (var scene in _scenario.scenes)
            {
                if (scene == null ||
                    string.IsNullOrWhiteSpace(scene.id) ||
                    !_sceneById.ContainsKey(scene.id))
                {
                    continue;
                }

                changed |= _unlockedSceneIds.Add(scene.id);
            }

            if (changed)
            {
                SaveUnlocks();
            }
        }

        private void ResetRouteProgress()
        {
            var startSceneId = GetStartSceneId();
            _unlockedSceneIds.Clear();
            if (!string.IsNullOrWhiteSpace(startSceneId) && _sceneById.ContainsKey(startSceneId))
            {
                _unlockedSceneIds.Add(startSceneId);
            }

            _visitedSceneIds.Clear();
            _completedMiniGameSceneIds.Clear();
            _miniGameAffectionDeltasBySceneId.Clear();
            _currentSceneId = startSceneId;
            _routeNotice = string.Empty;

            var startingGaeunAffection = _scenario.startingGaeunAffection != 0
                ? _scenario.startingGaeunAffection
                : _scenario.startingAffection;
            _gaeunAffection = Mathf.Max(0, startingGaeunAffection);
            _minyongAffection = Mathf.Max(0, _scenario.startingMinyongAffection);
            SaveUnlocks();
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

        private sealed class FlowLayout
        {
            public readonly Dictionary<string, Vector2> Positions = new Dictionary<string, Vector2>();
            public float ContentWidth;
            public float ContentHeight;
            public float MinContentOffsetX;
            public float MaxContentOffsetX;
            public float InitialOffsetX;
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

        private void OnEnable()
        {
            WordSentenceClickAudioSettings.Changed += ApplySceneVideoVolume;
        }

        private void OnDisable()
        {
            WordSentenceClickAudioSettings.Changed -= ApplySceneVideoVolume;
        }

        private void OnDestroy()
        {
            ReleaseSceneVideo();
        }

        private void ClearChildren()
        {
            ReleaseSceneVideo();
            _escapeMenu = null;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private void ApplySceneVideoVolume()
        {
            if (_sceneVideoAudioSource == null)
            {
                return;
            }

            var volume = WordSentenceClickAudioSettings.VideoVolume;
            _sceneVideoAudioSource.mute = volume <= 0.001f;
            _sceneVideoAudioSource.volume = volume;
        }

        private void ReleaseSceneVideo()
        {
            if (_sceneVideoSkipRoutine != null)
            {
                StopCoroutine(_sceneVideoSkipRoutine);
                _sceneVideoSkipRoutine = null;
            }

            RemoveSceneVideoControls();

            if (_sceneVideoPlayer != null)
            {
                _sceneVideoPlayer.prepareCompleted -= HandleSceneVideoPrepared;
                _sceneVideoPlayer.loopPointReached -= HandleSceneVideoEnded;
                _sceneVideoPlayer.errorReceived -= HandleSceneVideoError;
                if (_sceneVideoPlayer.isPlaying)
                {
                    _sceneVideoPlayer.Stop();
                }
            }

            if (_sceneVideoTexture != null)
            {
                _sceneVideoTexture.Release();
                Destroy(_sceneVideoTexture);
            }

            _sceneVideoPlayer = null;
            _sceneVideoAudioSource = null;
            _sceneVideoTexture = null;
            _sceneVideoStatusText = null;
            _sceneVideoAspectFitter = null;
            _sceneVideoControls = null;
            _sceneVideoSceneId = null;
            _skippingSceneVideo = false;
        }

        private void RemoveSceneVideoControls()
        {
            if (_sceneVideoControls != null)
            {
                Destroy(_sceneVideoControls.gameObject);
            }

            _sceneVideoControls = null;
            _sceneVideoStatusText = null;
        }

        private void StopSceneVideoPlayerKeepingFrame()
        {
            if (_sceneVideoPlayer == null)
            {
                return;
            }

            _sceneVideoPlayer.prepareCompleted -= HandleSceneVideoPrepared;
            _sceneVideoPlayer.loopPointReached -= HandleSceneVideoEnded;
            _sceneVideoPlayer.errorReceived -= HandleSceneVideoError;
            Destroy(_sceneVideoPlayer.gameObject);
            _sceneVideoPlayer = null;
            _sceneVideoAudioSource = null;
            _skippingSceneVideo = false;
        }

        private static VisualNovelRouteScenarioConfig CreateFallbackScenario()
        {
            return new VisualNovelRouteScenarioConfig
            {
                startSceneId = StartSceneId,
                startingAffection = DefaultStartingAffection,
                startingGaeunAffection = DefaultStartingAffection,
                startingMinyongAffection = 0,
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
        public int startingGaeunAffection;
        public int startingMinyongAffection;
        public VisualNovelRouteScene[] scenes;
    }

    [Serializable]
    public sealed class VisualNovelRouteScene
    {
        public string id;
        public string chapter;
        public string title;
        public string kind;
        public string video;
        public float flowX;
        public float flowY;
        public VisualNovelRouteNarration narration;
        public VisualNovelRouteMiniGame miniGame;
        public VisualNovelRouteChoice[] choices;
    }

    [Serializable]
    public sealed class VisualNovelRouteMiniGame
    {
        public string kind;
        public int successAffectionDelta = 1;
        public int failureAffectionDelta = -1;
        public int successGaeunAffectionDelta;
        public int failureGaeunAffectionDelta;
        public int successMinyongAffectionDelta;
        public int failureMinyongAffectionDelta;
        public string successTargetId;
        public string failureTargetId;
        public VisualNovelRouteResultTarget[] resultTargets;

        public int GetSuccessGaeunAffectionDelta()
        {
            return successGaeunAffectionDelta != 0 ? successGaeunAffectionDelta : successAffectionDelta;
        }

        public int GetFailureGaeunAffectionDelta()
        {
            return failureGaeunAffectionDelta != 0 ? failureGaeunAffectionDelta : failureAffectionDelta;
        }
    }

    [Serializable]
    public sealed class VisualNovelRouteResultTarget
    {
        public string resultKey;
        public string targetId;
        public int affectionDelta;
        public int gaeunAffectionDelta;
        public int minyongAffectionDelta;
        public VisualNovelRouteNarration narration;

        public int GetGaeunAffectionDelta()
        {
            return gaeunAffectionDelta != 0 ? gaeunAffectionDelta : affectionDelta;
        }
    }

    [Serializable]
    public sealed class VisualNovelRouteChoice
    {
        public string label;
        public string targetId;
        public int affectionDelta;
        public int gaeunAffectionDelta;
        public int minyongAffectionDelta;
        public int minAffection;
        public int minGaeunAffection;
        public int minMinyongAffection;
        public string fallbackTargetId;
        public string requiredVisitedSceneId;
        public string zeroGaeunAffectionTargetId;
        public VisualNovelRouteNarration narration;

        public int GetGaeunAffectionDelta()
        {
            return gaeunAffectionDelta != 0 ? gaeunAffectionDelta : affectionDelta;
        }

        public int GetMinGaeunAffection()
        {
            return minGaeunAffection != 0 ? minGaeunAffection : minAffection;
        }
    }

    [Serializable]
    public sealed class VisualNovelRouteNarration
    {
        public string title;
        public string[] lines;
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
        private float _minHorizontalOffset;
        private float _maxHorizontalOffset;
        private float _fixedY;

        public void Configure(RectTransform content, float minHorizontalOffset, float maxHorizontalOffset, float fixedY)
        {
            _content = content;
            _viewport = GetComponent<RectTransform>();
            _minHorizontalOffset = Mathf.Min(minHorizontalOffset, maxHorizontalOffset);
            _maxHorizontalOffset = Mathf.Max(minHorizontalOffset, maxHorizontalOffset);
            _fixedY = fixedY;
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

            position.x = Mathf.Clamp(position.x, _minHorizontalOffset, _maxHorizontalOffset);
            position.y = _fixedY;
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
