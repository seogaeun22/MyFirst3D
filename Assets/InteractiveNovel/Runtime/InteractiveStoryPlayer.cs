using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MyFirst3D.InteractiveNovel
{
    public sealed class InteractiveStoryPlayer : MonoBehaviour
    {
        private enum PlaybackPhase
        {
            Video,
            Choice,
            MiniGame,
            Ending
        }

        [Serializable]
        private sealed class SaveData
        {
            public string StoryId;
            public string NodeId;
            public double VideoTime;
            public PlaybackPhase Phase;
        }

        [Header("Story")]
        [SerializeField] private InteractiveStory story;
        [SerializeField] private bool playOnStart = true;

        [Header("Video")]
        [SerializeField] private VideoPlayer videoPlayer;

        [Header("Choices")]
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private RectTransform choiceContainer;
        [SerializeField] private Button choiceButtonTemplate;

        [Header("Mini Game")]
        [SerializeField] private Transform miniGameContainer;

        [Header("Save/Load")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;

        public StoryNode CurrentNode { get; private set; }
        public bool HasSave => story != null && PlayerPrefs.HasKey(SaveKey);
        public event Action<StoryNode> NodeStarted;
        public event Action StoryEnded;

        private readonly List<Button> _choiceButtons = new();
        private readonly Dictionary<VideoClip, VideoPlayer> _preparedVideos = new();
        private MiniGameBehaviour _miniGame;
        private PlaybackPhase _phase;
        private SaveData _pendingLoad;
        private StoryNode _pendingPlayNode;
        private bool _restoring;
        private Canvas _runtimeCanvas;
        private EventSystem _runtimeEventSystem;
        private Camera _runtimeVideoCamera;
        private VideoPlayer _originalVideoPlayer;

        private string SaveKey => $"InteractiveNovel.Save.{story.Id}";

        private void Awake()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            _originalVideoPlayer = videoPlayer;
            EnsureRuntimeUi();
            AssertSetup();

            choiceButtonTemplate.gameObject.SetActive(false);
            choicePanel.SetActive(false);
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            SubscribeVideoPlayer(videoPlayer);
        }

        private void Start()
        {
            if (playOnStart && CurrentNode == null)
            {
                PlayNode(story.StartNode);
            }
        }

        private void OnDestroy()
        {
            ClearPreparedVideos();
            ReleaseVideoOutput();

            if (_runtimeCanvas != null)
            {
                Destroy(_runtimeCanvas.gameObject);
            }

            if (_runtimeEventSystem != null)
            {
                Destroy(_runtimeEventSystem.gameObject);
            }

            if (_runtimeVideoCamera != null)
            {
                Destroy(_runtimeVideoCamera.gameObject);
            }

            if (videoPlayer != null)
            {
                UnsubscribeVideoPlayer(videoPlayer);
                if (videoPlayer != _originalVideoPlayer)
                {
                    Destroy(videoPlayer.gameObject);
                }
            }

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

            var preparedVideo = TakePreparedVideo(node.Video);
            Debug.Assert(
                preparedVideo == null || preparedVideo.clip == node.Video,
                $"{node.DisplayName}: 다른 분기의 영상이 준비되었습니다.");
            ClearInteraction();
            UseVideoPlayer(preparedVideo);

            _restoring = false;
            _pendingLoad = null;
            _pendingPlayNode = node;
            _phase = PlaybackPhase.Video;
            CurrentNode = node;
            videoPlayer.clip = node.Video;

            if (videoPlayer.isPrepared)
            {
                PlayPreparedVideo();
            }
            else if (preparedVideo == null)
            {
                videoPlayer.Prepare();
            }
        }

        public void Save()
        {
            if (CurrentNode == null)
            {
                Debug.LogWarning($"{name}: 저장할 진행 상황이 없습니다.", this);
                return;
            }

            var videoTime = videoPlayer.time;
            if (double.IsNaN(videoTime) || double.IsInfinity(videoTime) || videoTime < 0d)
            {
                videoTime = 0d;
            }

            var data = new SaveData
            {
                StoryId = story.Id,
                NodeId = CurrentNode.Id,
                VideoTime = videoTime,
                Phase = _phase
            };

            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            Debug.Log(
                $"{name}: '{CurrentNode.DisplayName}' 저장 완료 ({_phase}, {videoTime:F2}s).",
                this);
        }

        public void Load()
        {
            if (!HasSave)
            {
                Debug.LogWarning($"{name}: 불러올 저장 데이터가 없습니다.", this);
                return;
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"{name}: 저장 데이터 형식이 손상되었습니다.\n{exception.Message}", this);
                return;
            }

            if (!TryValidateSave(data, out var node, out var error))
            {
                Debug.LogError($"{name}: 저장 데이터를 불러올 수 없습니다. {error}", this);
                return;
            }

            ClearInteraction();
            videoPlayer.Stop();

            CurrentNode = node;
            videoPlayer.clip = node.Video;
            _phase = data.Phase;
            _pendingLoad = data;
            _pendingPlayNode = null;
            _restoring = true;
            videoPlayer.Prepare();
        }

        public void DeleteSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        private void HandleVideoEnded(VideoPlayer source)
        {
            if (source != videoPlayer || CurrentNode == null || _restoring)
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
                    _phase = PlaybackPhase.Ending;
                    ReleaseVideoOutput();
                    StoryEnded?.Invoke();
                    break;
                case StoryNodeType.None:
                    PlayFirstNoneTransitionOrHold();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void PlayFirstNoneTransitionOrHold()
        {
            foreach (var transition in CurrentNode.Transitions)
            {
                if (transition?.Target == null)
                {
                    continue;
                }

                PlayNode(transition.Target);
                return;
            }

            _phase = PlaybackPhase.Video;
        }

        private void ShowChoices()
        {
            _phase = PlaybackPhase.Choice;
            choicePanel.SetActive(true);
            PrepareChoiceVideos();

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

        private void PrepareChoiceVideos()
        {
            if (CurrentNode.Type != StoryNodeType.Choice)
            {
                return;
            }

            foreach (var transition in CurrentNode.Transitions)
            {
                var clip = transition.Target.Video;
                if (_preparedVideos.ContainsKey(clip))
                {
                    continue;
                }

                var prepared = Instantiate(videoPlayer, videoPlayer.transform.parent);
                prepared.name = $"Prepared - {clip.name}";
                prepared.playOnAwake = false;
                prepared.Stop();
                prepared.clip = clip;
                prepared.prepareCompleted += HandlePreloadCompleted;
                prepared.errorReceived += HandlePreloadError;
                _preparedVideos.Add(clip, prepared);
                prepared.Prepare();
            }
        }

        private VideoPlayer TakePreparedVideo(VideoClip clip)
        {
            if (!_preparedVideos.TryGetValue(clip, out var prepared))
            {
                return null;
            }

            _preparedVideos.Remove(clip);
            return prepared;
        }

        private void UseVideoPlayer(VideoPlayer prepared)
        {
            if (prepared == null)
            {
                videoPlayer.Stop();
                return;
            }

            var previous = videoPlayer;
            UnsubscribeVideoPlayer(previous);
            previous.Stop();

            prepared.prepareCompleted -= HandlePreloadCompleted;
            prepared.errorReceived -= HandlePreloadError;
            videoPlayer = prepared;
            SubscribeVideoPlayer(videoPlayer);

            if (previous != _originalVideoPlayer)
            {
                Destroy(previous.gameObject);
            }
        }

        private void PlayPreparedVideo()
        {
            Debug.Assert(videoPlayer.isPrepared, $"{videoPlayer.name}: 영상 준비가 완료되지 않았습니다.");
            Debug.Assert(_pendingPlayNode == CurrentNode, $"{name}: 준비 중인 노드가 현재 노드와 다릅니다.");

            _pendingPlayNode = null;
            videoPlayer.Play();
            NodeStarted?.Invoke(CurrentNode);
            PrepareChoiceVideos();
        }

        private void HandlePreloadCompleted(VideoPlayer source)
        {
            source.prepareCompleted -= HandlePreloadCompleted;
            Debug.Log($"{name}: '{source.clip.name}' 다음 영상 준비 완료.", this);
        }

        private void HandlePreloadError(VideoPlayer source, string message)
        {
            source.prepareCompleted -= HandlePreloadCompleted;
            source.errorReceived -= HandlePreloadError;

            if (source.clip != null &&
                _preparedVideos.TryGetValue(source.clip, out var prepared) &&
                prepared == source)
            {
                _preparedVideos.Remove(source.clip);
            }

            Debug.LogError($"{name}: '{source.clip?.name}' 다음 영상 준비 실패 - {message}", source);
            Destroy(source.gameObject);
        }

        private void ClearPreparedVideos()
        {
            foreach (var prepared in _preparedVideos.Values)
            {
                if (prepared == null)
                {
                    continue;
                }

                prepared.prepareCompleted -= HandlePreloadCompleted;
                prepared.errorReceived -= HandlePreloadError;
                prepared.Stop();
                Destroy(prepared.gameObject);
            }

            _preparedVideos.Clear();
        }

        private void ReleaseVideoOutput()
        {
            if (videoPlayer == null)
            {
                return;
            }

            videoPlayer.Stop();
            var target = videoPlayer.targetTexture;
            if (target == null || !target.IsCreated())
            {
                return;
            }

            target.Release();
            Debug.Assert(!target.IsCreated(), $"{target.name}: RenderTexture 해제에 실패했습니다.");
        }

        private void SubscribeVideoPlayer(VideoPlayer player)
        {
            player.loopPointReached += HandleVideoEnded;
            player.prepareCompleted += HandleVideoPrepared;
            player.seekCompleted += HandleVideoSeekCompleted;
            player.errorReceived += HandleVideoError;
        }

        private void UnsubscribeVideoPlayer(VideoPlayer player)
        {
            player.loopPointReached -= HandleVideoEnded;
            player.prepareCompleted -= HandleVideoPrepared;
            player.seekCompleted -= HandleVideoSeekCompleted;
            player.errorReceived -= HandleVideoError;
        }

        private void StartMiniGame()
        {
            _phase = PlaybackPhase.MiniGame;
            _miniGame = Instantiate(CurrentNode.MiniGamePrefab, miniGameContainer);
            _miniGame.Completed += HandleMiniGameCompleted;
            _miniGame.Begin();
        }

        private void HandleVideoPrepared(VideoPlayer source)
        {
            if (source != videoPlayer)
            {
                return;
            }

            if (!_restoring)
            {
                if (_pendingPlayNode == CurrentNode)
                {
                    PlayPreparedVideo();
                }

                return;
            }

            if (_pendingLoad == null)
            {
                return;
            }

            var maxTime = source.length;
            if (maxTime > 0d && !double.IsInfinity(maxTime))
            {
                var frameDuration = source.frameRate > 0f ? 1d / source.frameRate : 0.05d;
                maxTime = Math.Max(0d, maxTime - frameDuration);
            }
            else
            {
                maxTime = _pendingLoad.VideoTime;
            }

            source.time = Math.Min(_pendingLoad.VideoTime, maxTime);

            if (_pendingLoad.Phase != PlaybackPhase.Video)
            {
                return;
            }

            _phase = PlaybackPhase.Video;
            _restoring = false;
            _pendingLoad = null;
            source.Play();
            NodeStarted?.Invoke(CurrentNode);
            PrepareChoiceVideos();
            LogLoadCompleted();
        }

        private void HandleVideoSeekCompleted(VideoPlayer source)
        {
            if (source != videoPlayer ||
                !_restoring ||
                _pendingLoad == null ||
                _pendingLoad.Phase == PlaybackPhase.Video)
            {
                return;
            }

            source.Pause();
            var restoredPhase = _pendingLoad.Phase;
            _restoring = false;
            _pendingLoad = null;
            NodeStarted?.Invoke(CurrentNode);
            LogLoadCompleted();

            switch (restoredPhase)
            {
                case PlaybackPhase.Choice:
                    ShowChoices();
                    break;
                case PlaybackPhase.MiniGame:
                    // ponytail: 범용 미니게임 상태는 저장하지 않고 재시작한다. 필요할 때 전용 저장 계약을 추가한다.
                    StartMiniGame();
                    break;
                case PlaybackPhase.Ending:
                    _phase = PlaybackPhase.Ending;
                    ReleaseVideoOutput();
                    StoryEnded?.Invoke();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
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
            ClearPreparedVideos();

            if (_miniGame == null)
            {
                return;
            }

            _miniGame.Completed -= HandleMiniGameCompleted;
            Destroy(_miniGame.gameObject);
            _miniGame = null;
        }

        private void EnsureRuntimeUi()
        {
            EnsureVideoPlayer();

            var needsChoiceUi =
                choicePanel == null ||
                choiceContainer == null ||
                choiceButtonTemplate == null;

            if (needsChoiceUi)
            {
                var canvas = FindAssignedCanvas() ?? CreateRuntimeCanvas();

                if (choicePanel == null)
                {
                    choicePanel = CreateChoicePanel(canvas.transform);
                }

                if (choiceContainer == null)
                {
                    choiceContainer = CreateChoiceContainer(choicePanel.transform);
                }

                if (choiceButtonTemplate == null)
                {
                    choiceButtonTemplate = CreateRuntimeButton(
                        choiceContainer,
                        "선택지",
                        new Vector2(680f, 64f));
                }

                choiceButtonTemplate.gameObject.SetActive(false);
                CreateSaveLoadControls(canvas.transform);

                Debug.Log($"{name}: 누락된 인터랙티브 스토리 UI를 런타임에 생성했습니다.", this);
            }

            if (miniGameContainer == null)
            {
                var container = new GameObject("Mini Game Container");
                container.transform.SetParent(transform, false);
                miniGameContainer = container.transform;
            }

            EnsureEventSystem();
        }

        private void EnsureVideoPlayer()
        {
            if (videoPlayer != null)
            {
                return;
            }

            var videoObject = new GameObject("Runtime Video Player", typeof(VideoPlayer));
            videoObject.transform.SetParent(transform, false);

            videoPlayer = videoObject.GetComponent<VideoPlayer>();
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.renderMode = VideoRenderMode.CameraNearPlane;
            videoPlayer.targetCamera = FindVideoCamera();
            videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;

            Debug.Log($"{name}: 누락된 VideoPlayer를 런타임에 생성했습니다.", this);
        }

        private Camera FindVideoCamera()
        {
            var camera = Camera.main ?? FindFirstObjectByType<Camera>();
            if (camera != null)
            {
                return camera;
            }

            var cameraObject = new GameObject("Interactive Story Camera", typeof(Camera));
            _runtimeVideoCamera = cameraObject.GetComponent<Camera>();
            _runtimeVideoCamera.clearFlags = CameraClearFlags.SolidColor;
            _runtimeVideoCamera.backgroundColor = Color.black;
            return _runtimeVideoCamera;
        }

        private Canvas FindAssignedCanvas()
        {
            if (choicePanel == null)
                return null;

            return choicePanel?.GetComponentInParent<Canvas>() ??
                   choiceContainer?.GetComponentInParent<Canvas>() ??
                   choiceButtonTemplate?.GetComponentInParent<Canvas>();
        }

        private Canvas CreateRuntimeCanvas()
        {
            var canvasObject = new GameObject(
                "Interactive Story Runtime UI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            _runtimeCanvas = canvasObject.GetComponent<Canvas>();
            _runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _runtimeCanvas.sortingOrder = 1000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return _runtimeCanvas;
        }

        private static GameObject CreateChoicePanel(Transform parent)
        {
            var panel = DefaultControls.CreatePanel(default);
            panel.name = "Choice Panel";
            panel.transform.SetParent(parent, false);

            var rect = panel.GetComponent<RectTransform>();
            Stretch(rect);

            var image = panel.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.45f);
            return panel;
        }

        private static RectTransform CreateChoiceContainer(Transform parent)
        {
            var container = new GameObject(
                "Choices",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            container.transform.SetParent(parent, false);

            var rect = container.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.12f);
            rect.anchorMax = new Vector2(0.5f, 0.12f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(720f, 0f);

            var layout = container.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = container.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rect;
        }

        private Button CreateRuntimeButton(
            Transform parent,
            string label,
            Vector2 size)
        {
            var buttonObject = DefaultControls.CreateButton(default);
            buttonObject.name = $"{label} Button";
            buttonObject.transform.SetParent(parent, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            var layout = buttonObject.AddComponent<LayoutElement>();
            layout.preferredWidth = size.x;
            layout.preferredHeight = size.y;

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.28f, 0.52f, 0.96f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.2f, 0.42f, 0.72f, 1f);
            colors.pressedColor = new Color(0.08f, 0.18f, 0.35f, 1f);
            button.colors = colors;

            var text = buttonObject.GetComponentInChildren<Text>();
            var textRect = text.rectTransform;
            textRect.offsetMin = new Vector2(16f, 6f);
            textRect.offsetMax = new Vector2(-16f, -6f);

            text.text = label;
            text.fontSize = 28;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = 28;
            return button;
        }

        private void CreateSaveLoadControls(Transform parent)
        {
            var controls = new GameObject(
                "Save Load Controls",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter));
            controls.transform.SetParent(parent, false);

            var rect = controls.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-24f, -24f);
            rect.sizeDelta = Vector2.zero;

            var layout = controls.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var fitter = controls.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (saveButton == null)
                saveButton = CreateRuntimeButton(controls.transform, "저장", new Vector2(140f, 52f));
            saveButton.onClick.AddListener(Save);

            if (loadButton == null)
                loadButton = CreateRuntimeButton(controls.transform, "불러오기", new Vector2(160f, 52f));
            loadButton.onClick.AddListener(Load);
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            _runtimeEventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
            _restoring = false;
            _pendingLoad = null;
            _pendingPlayNode = null;
            Debug.LogError(
                $"{name}: '{CurrentNode?.DisplayName}' 영상 재생 실패 - {message}",
                source);
        }

        private bool TryValidateSave(
            SaveData data,
            out StoryNode node,
            out string error)
        {
            node = null;

            if (data == null)
            {
                error = "내용이 비어 있습니다.";
                return false;
            }

            if (!string.Equals(data.StoryId, story.Id, StringComparison.Ordinal))
            {
                error = "다른 스토리의 저장 데이터입니다.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(data.NodeId) ||
                (node = story.FindNode(data.NodeId)) == null)
            {
                error = "저장된 노드를 찾을 수 없습니다.";
                return false;
            }

            if (double.IsNaN(data.VideoTime) ||
                double.IsInfinity(data.VideoTime) ||
                data.VideoTime < 0d)
            {
                error = "영상 시간이 올바르지 않습니다.";
                return false;
            }

            if (!Enum.IsDefined(typeof(PlaybackPhase), data.Phase))
            {
                error = "재생 단계가 올바르지 않습니다.";
                return false;
            }

            error = null;
            return true;
        }

        private void LogLoadCompleted()
        {
            Debug.Log(
                $"{name}: '{CurrentNode.DisplayName}' 불러오기 완료 ({_phase}, {videoPlayer.time:F2}s).",
                this);
        }
    }
}
