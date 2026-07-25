using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace MyFirst3D.InteractiveNovel.Voice
{
    public sealed class ApiTextScoreTester : MonoBehaviour
    {
        [SerializeField] private VoiceApiClient apiClient;

        [Header("Score Context")]
        [Tooltip("Sent to the API as situation. Set this differently for each minigame scene.")]
        [TextArea(3, 8)]
        [SerializeField] private string situation = "API text score test scene.";

        [Tooltip("Sent to the API as scoreGuide. Describe how this minigame should judge the typed text.")]
        [TextArea(3, 10)]
        [SerializeField] private string scoreGuide =
            "Judge how well the typed response fits the situation as affection from 0.0 to 10.0.";

        [Header("UI")]
        [SerializeField] private bool focusInputOnPlay = true;
        [SerializeField] private int fontSize = 24;

        private readonly VoiceScoreRequest _request = new()
        {
            SceneId = "api_text_score",
            NpcLine = "",
            SpeakerName = "Player",
            TargetName = "Target"
        };

        private Canvas _canvas;
        private InputField _inputField;
        private Text _typingText;
        private Text _resultText;
        private bool _isSubmitting;

        private void Awake()
        {
            apiClient ??= GetComponent<VoiceApiClient>();
            apiClient ??= gameObject.AddComponent<VoiceApiClient>();
            EnsureUi();
        }

        private void Update()
        {
            EnsureEventSystem();

            if (_inputField == null)
            {
                EnsureUi();
            }

            if (focusInputOnPlay &&
                _inputField != null &&
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == null)
            {
                FocusInput();
            }

            UpdateTypingText();

            if (!_isSubmitting && WasSubmitPressed())
            {
                SubmitCurrentText();
            }
        }

        private void EnsureUi()
        {
            if (_inputField != null)
            {
                return;
            }

            EnsureEventSystem();

            var canvasObject = new GameObject(
                "[API Text Score Test UI]",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasObject.GetComponent<RectTransform>();
            Stretch(root, 0f, 0f, 0f, 0f);

            var topPanel = AddPanel("Current Typing Panel", root, new Color(0.05f, 0.06f, 0.08f, 0.82f));
            StretchHorizontalFromTop(topPanel.rectTransform, 24f, 24f, 24f, 104f);
            _typingText = AddText(
                "Current Typing Text",
                topPanel.transform,
                "Typing: ",
                fontSize,
                TextAnchor.MiddleLeft,
                Color.white);
            Stretch(_typingText.rectTransform, 18f, 18f, 12f, 12f);

            var resultPanel = AddPanel("Result Panel", root, new Color(0.08f, 0.09f, 0.12f, 0.78f));
            Stretch(resultPanel.rectTransform, 24f, 24f, 152f, 132f);
            _resultText = AddText(
                "Result Text",
                resultPanel.transform,
                "Result will appear here.",
                fontSize,
                TextAnchor.UpperLeft,
                new Color(0.92f, 0.94f, 1f, 1f));
            Stretch(_resultText.rectTransform, 18f, 18f, 18f, 18f);

            var inputPanel = AddPanel("Input Panel", root, new Color(0.02f, 0.03f, 0.04f, 0.92f));
            StretchHorizontalFromBottom(inputPanel.rectTransform, 24f, 24f, 24f, 92f);
            _inputField = AddInputField(inputPanel.transform);
            Stretch(_inputField.GetComponent<RectTransform>(), 16f, 16f, 14f, 14f);
            _inputField.onValueChanged.AddListener(_ => UpdateTypingText());

            if (focusInputOnPlay)
            {
                StartCoroutine(FocusInputNextFrame());
            }
        }

        private IEnumerator FocusInputNextFrame()
        {
            yield return null;

            if (_inputField == null)
            {
                yield break;
            }

            _inputField.Select();
            _inputField.ActivateInputField();
        }

        private void UpdateTypingText()
        {
            if (_typingText == null || _inputField == null)
            {
                return;
            }

            _typingText.text = $"Typing: {_inputField.text}";
        }

        private void SubmitCurrentText()
        {
            var text = _inputField != null ? _inputField.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                SetResult("Type something before submitting.");
                FocusInput();
                return;
            }

            _isSubmitting = true;
            SetResult("Sending to API...");
            StartCoroutine(apiClient.ScoreTranscript(
                text,
                ResolveRequest(),
                HandleScore,
                HandleError));
        }

        private VoiceScoreRequest ResolveRequest()
        {
            _request.Situation = situation ?? string.Empty;
            _request.ScoreGuide = scoreGuide ?? string.Empty;
            return _request;
        }

        private void HandleScore(VoiceScoreResult result)
        {
            _isSubmitting = false;
            SetResult($"Score: {result.score:0.0}");
            FocusInput();
        }

        private void HandleError(string error)
        {
            _isSubmitting = false;
            SetResult($"API failed: {error}");
            FocusInput();
        }

        private void SetResult(string message)
        {
            if (_resultText != null)
            {
                _resultText.text = message;
            }

            Debug.Log(message, this);
        }

        private void FocusInput()
        {
            if (!focusInputOnPlay || _inputField == null)
            {
                return;
            }

            _inputField.Select();
            _inputField.ActivateInputField();
        }

        private static bool WasSubmitPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true ||
                Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
            return false;
#endif
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystem = new GameObject("[API Text Score EventSystem]", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<InputSystemUIInputModule>();
#elif ENABLE_LEGACY_INPUT_MANAGER
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        private InputField AddInputField(Transform parent)
        {
            var inputObject = new GameObject(
                "Text Score Input",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(InputField));
            inputObject.transform.SetParent(parent, false);

            var image = inputObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.96f);

            var text = AddText(
                "Input Text",
                inputObject.transform,
                string.Empty,
                fontSize,
                TextAnchor.MiddleLeft,
                Color.black);
            Stretch(text.rectTransform, 14f, 14f, 8f, 8f);

            var placeholder = AddText(
                "Placeholder",
                inputObject.transform,
                "Type text and press Enter",
                fontSize,
                TextAnchor.MiddleLeft,
                new Color(0.32f, 0.34f, 0.38f, 0.75f));
            Stretch(placeholder.rectTransform, 14f, 14f, 8f, 8f);

            var inputField = inputObject.GetComponent<InputField>();
            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            inputField.lineType = InputField.LineType.SingleLine;
            inputField.characterLimit = 500;
            inputField.caretColor = Color.black;
            inputField.selectionColor = new Color(0.35f, 0.56f, 1f, 0.45f);
            return inputField;
        }

        private static Image AddPanel(string name, Transform parent, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text AddText(
            string name,
            Transform parent,
            string value,
            int size,
            TextAnchor alignment,
            Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            var text = gameObject.GetComponent<Text>();
            text.font = CreateUiFont();
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            return text;
        }

        private static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void StretchHorizontalFromTop(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void StretchHorizontalFromBottom(RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private static Font CreateUiFont()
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
