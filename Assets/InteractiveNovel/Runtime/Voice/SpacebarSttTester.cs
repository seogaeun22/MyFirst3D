using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MyFirst3D.InteractiveNovel.Voice
{
    public sealed class SpacebarSttTester : MonoBehaviour
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        [SerializeField] private KeyCode recordKey = KeyCode.Space;
#endif
        [SerializeField] private LocalSpeechToTextRecognizer speechToText;
        [SerializeField] private bool showOverlay = true;
        [SerializeField] private Rect overlayRect = new(20f, 20f, 760f, 150f);
        [SerializeField] private int fontSize = 24;

        private const string IdleMessage = "Hold SPACE to record for Whisper. Release SPACE to transcribe locally.";

        private string _message = IdleMessage;
        private bool _isSending;
        private GameObject _overlayCanvas;
        private Text _overlayText;
        private TextMesh _worldText;

        private void Awake()
        {
            speechToText ??= GetComponent<LocalSpeechToTextRecognizer>();
            speechToText ??= gameObject.AddComponent<LocalSpeechToTextRecognizer>();

            EnsureOverlay();
            SetMessage(IdleMessage);
        }

        private void Update()
        {
            if (showOverlay && _overlayText == null)
            {
                EnsureOverlay();
                SetMessage(_message);
            }

            if (_isSending)
            {
                return;
            }

            if (speechToText != null && speechToText.IsListening)
            {
                var currentText = speechToText.CurrentText;
                if (!string.IsNullOrWhiteSpace(currentText))
                {
                    SetMessage(currentText);
                }
            }

            if (GetRecordKeyDown())
            {
                StartRecording();
            }

            if (GetRecordKeyUp())
            {
                StopRecordingAndTranscribe();
            }
        }

        private void StartRecording()
        {
            if (!speechToText.TryStartListening(out var error))
            {
                SetMessage($"Local STT failed to start: {error}");
                return;
            }

            SetMessage("Recording for Whisper... release SPACE to transcribe.");
        }

        private void StopRecordingAndTranscribe()
        {
            if (speechToText == null || !speechToText.IsListening)
            {
                return;
            }

            _isSending = true;
            SetMessage("Running local Whisper transcription...");

            StartCoroutine(speechToText.StopListening(
                HandleTranscription,
                HandleError));
        }

        private void HandleTranscription(VoiceTranscriptionResult result)
        {
            _isSending = false;

            var transcript = result?.transcript?.Trim();
            SetMessage(string.IsNullOrEmpty(transcript)
                ? "No speech detected."
                : transcript);
        }

        private void HandleError(string error)
        {
            _isSending = false;
            SetMessage($"STT failed: {error}");
        }

        private bool GetRecordKeyDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(recordKey);
#else
            return false;
#endif
        }

        private bool GetRecordKeyUp()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current?.spaceKey.wasReleasedThisFrame == true)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyUp(recordKey);
#else
            return false;
#endif
        }

        private void EnsureOverlay()
        {
            if (!showOverlay || _overlayText != null)
            {
                return;
            }

            _overlayCanvas = new GameObject(
                "[STT Test Overlay]",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            _overlayCanvas.transform.SetParent(transform, false);
            var canvasRect = _overlayCanvas.GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;

            var canvas = _overlayCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10000;

            var scaler = _overlayCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(_overlayCanvas.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(overlayRect.x, -overlayRect.y);
            panelRect.sizeDelta = new Vector2(overlayRect.width, overlayRect.height);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);

            var textObject = new GameObject("Message", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(panel.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 14f);
            textRect.offsetMax = new Vector2(-16f, -14f);

            _overlayText = textObject.GetComponent<Text>();
            _overlayText.font = CreateOverlayFont();
            _overlayText.fontSize = fontSize;
            _overlayText.resizeTextForBestFit = true;
            _overlayText.resizeTextMinSize = 14;
            _overlayText.resizeTextMaxSize = fontSize;
            _overlayText.alignment = TextAnchor.UpperLeft;
            _overlayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _overlayText.verticalOverflow = VerticalWrapMode.Truncate;
            _overlayText.color = Color.white;

            EnsureWorldTextFallback();
            Debug.Log("STT test overlay canvas created.");
        }

        private void SetMessage(string message)
        {
            _message = message;
            if (_overlayText != null)
            {
                _overlayText.text = _message;
            }

            if (_worldText != null)
            {
                _worldText.text = _message;
            }
        }

        private void EnsureWorldTextFallback()
        {
            if (_worldText != null)
            {
                return;
            }

            var worldTextObject = new GameObject("[STT Test World Label]");
            worldTextObject.transform.SetParent(transform, false);

            var camera = Camera.main;
            if (camera != null)
            {
                var distance = Mathf.Abs(camera.transform.position.z);
                worldTextObject.transform.position = camera.ViewportToWorldPoint(new Vector3(0.03f, 0.93f, distance));
            }
            else
            {
                worldTextObject.transform.localPosition = new Vector3(-4.7f, 2.7f, 0f);
            }

            _worldText = worldTextObject.AddComponent<TextMesh>();
            _worldText.anchor = TextAnchor.UpperLeft;
            _worldText.alignment = TextAlignment.Left;
            _worldText.characterSize = 0.12f;
            _worldText.fontSize = 48;
            _worldText.color = Color.white;

            var renderer = worldTextObject.GetComponent<MeshRenderer>();
            renderer ??= worldTextObject.AddComponent<MeshRenderer>();
            if (renderer != null)
            {
                if (_worldText.font != null)
                {
                    renderer.sharedMaterial = _worldText.font.material;
                }

                renderer.sortingOrder = 10000;
            }
        }

        private static Font CreateOverlayFont()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Segoe UI", "Arial" }, 32);
            if (font != null)
            {
                return font;
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
