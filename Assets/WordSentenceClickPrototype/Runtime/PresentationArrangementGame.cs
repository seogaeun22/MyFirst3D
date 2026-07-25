using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [AddComponentMenu("Word Sentence Click Prototype/Presentation Arrangement Game")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PresentationArrangementGame : MonoBehaviour
    {
        private const float TimeLimitSeconds = 60f;
        private const float CompleteDelaySeconds = 2.2f;

        private static readonly Color Background = new Color(1f, 0.97f, 0.98f, 1f);
        private static readonly Color Surface = Color.white;
        private static readonly Color SoftPink = new Color(1f, 0.89f, 0.93f, 1f);
        private static readonly Color MainPink = new Color(0.96f, 0.48f, 0.63f, 1f);
        private static readonly Color AccentPink = new Color(0.9f, 0.2f, 0.43f, 1f);
        private static readonly Color DeepPink = new Color(0.79f, 0.09f, 0.33f, 1f);
        private static readonly Color TextDark = new Color(0.22f, 0.2f, 0.22f, 1f);
        private static readonly Color TextSoft = new Color(0.56f, 0.5f, 0.54f, 1f);
        private static readonly Color Border = new Color(0.91f, 0.81f, 0.85f, 1f);

        private readonly PresentationChoice[] _choices =
        {
            new PresentationChoice("게임 소개", "TOP VIEW\nDEFENSE", "무대 첫 문장", new Color(1f, 0.72f, 0.82f, 1f)),
            new PresentationChoice("핵심 시스템", "ROUND\nECHO", "다음 라운드에 남는 플레이", new Color(1f, 0.82f, 0.64f, 1f)),
            new PresentationChoice("플레이 영상", "PLAY\nVIDEO", "마지막에 보여줄 장면", new Color(0.8f, 0.95f, 0.88f, 1f)),
            new PresentationChoice("드랍 아이템", "ITEM\nDROP", "설명 순서가 너무 세부적임", new Color(0.94f, 0.88f, 1f, 1f)),
            new PresentationChoice("새벽 셀카", "SLEEPY\nSELFIE", "발표 화면에는 부적절함", new Color(1f, 0.92f, 0.72f, 1f)),
            new PresentationChoice("보름달", "FULL\nMOON", "갑자기 늑대가 떠오름", new Color(0.86f, 0.9f, 1f, 1f))
        };

        private readonly string[] _slotLabels = { "1. 게임 소개", "2. 핵심 시스템", "3. 플레이 영상" };
        private readonly int[] _correctChoiceIndexes = { 0, 1, 2 };
        private readonly int[] _selectedChoiceIndexes = { 3, 0, 5 };
        private readonly Text[] _cardTitles = new Text[3];
        private readonly Text[] _cardIcons = new Text[3];
        private readonly Text[] _cardDescriptions = new Text[3];
        private readonly Image[] _cardImages = new Image[3];

        private RectTransform _root;
        private Image _timerFill;
        private Text _timerText;
        private Text _feedbackText;
        private GameObject _resultPanel;
        private Text _resultText;
        private float _remainingTime;
        private bool _finished;
        private Coroutine _completeRoutine;

        public event Action<string> Completed;

        public void Begin()
        {
            _root = GetComponent<RectTransform>();
            ClearChildren();
            _remainingTime = TimeLimitSeconds;
            _finished = false;
            BuildUi();
            RefreshAllSlots();
            UpdateHud();
        }

        private void Update()
        {
            if (_finished)
            {
                return;
            }

            _remainingTime -= Time.deltaTime;
            if (_remainingTime <= 0f)
            {
                Finish(false, "발표 화면을 완성하지 못했습니다.");
                return;
            }

            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            {
                CheckArrangement();
            }

            UpdateHud();
        }

        private void BuildUi()
        {
            var background = WordSentenceClickUi.AddTitleGradient("Presentation Background", _root);
            background.raycastTarget = false;
            WordSentenceClickUi.Stretch(background.rectTransform, 0f, 0f, 0f, 0f);

            var title = WordSentenceClickUi.AddText(
                "Presentation Title",
                _root,
                "발표 화면 배치",
                62,
                TextAnchor.MiddleCenter,
                DeepPink,
                FontStyle.Bold);
            title.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(title.rectTransform, new Vector2(880f, 82f), new Vector2(0f, 434f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Color.white;
            titleOutline.effectDistance = new Vector2(4f, -4f);

            var guide = WordSentenceClickUi.AddText(
                "Presentation Guide",
                _root,
                "제한시간 안에 게임 소개, 핵심 시스템, 플레이 영상 순서로 발표 화면을 완성하세요.",
                26,
                TextAnchor.MiddleCenter,
                TextSoft,
                FontStyle.Bold);
            WordSentenceClickUi.UseLightFont(guide);
            guide.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(guide.rectTransform, new Vector2(1120f, 46f), new Vector2(0f, 374f));

            BuildTimer();
            BuildBoard();
            BuildResultPanel();
        }

        private void BuildTimer()
        {
            var frame = WordSentenceClickUi.AddRoundedPanel("Presentation Timer Frame", _root, Surface);
            WordSentenceClickUi.Center(frame.rectTransform, new Vector2(820f, 46f), new Vector2(0f, 314f));
            var outline = frame.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(2f, -2f);

            _timerFill = WordSentenceClickUi.AddPillPanel("Presentation Timer Fill", frame.rectTransform, MainPink);
            WordSentenceClickUi.Stretch(_timerFill.rectTransform, 7f, 7f, 7f, 7f);

            _timerText = WordSentenceClickUi.AddText(
                "Presentation Timer Text",
                frame.rectTransform,
                string.Empty,
                22,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            _timerText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(_timerText.rectTransform, 14f, 14f, 5f, 5f);
        }

        private void BuildBoard()
        {
            var board = WordSentenceClickUi.AddRoundedPanel("Presentation Board", _root, new Color(1f, 1f, 1f, 0.96f));
            WordSentenceClickUi.Center(board.rectTransform, new Vector2(1540f, 590f), new Vector2(0f, -18f));
            var outline = board.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(2f, -2f);

            for (var i = 0; i < 3; i++)
            {
                BuildSlot(board.rectTransform, i, new Vector2(-500f + i * 500f, 32f));
            }

            _feedbackText = WordSentenceClickUi.AddText(
                "Presentation Feedback",
                board.rectTransform,
                "각 칸의 좌우 버튼으로 그림을 바꾸고, 완성 확인을 누르세요.",
                25,
                TextAnchor.MiddleCenter,
                TextSoft,
                FontStyle.Bold);
            WordSentenceClickUi.UseLightFont(_feedbackText);
            _feedbackText.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(_feedbackText.rectTransform, new Vector2(1120f, 46f), new Vector2(0f, -214f));

            var confirm = WordSentenceClickUi.AddPillPanel("Presentation Confirm Button", board.rectTransform, AccentPink);
            WordSentenceClickUi.Center(confirm.rectTransform, new Vector2(360f, 66f), new Vector2(0f, -258f));
            var confirmText = WordSentenceClickUi.AddText(
                "Presentation Confirm Text",
                confirm.rectTransform,
                "완성 확인",
                28,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            confirmText.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(confirmText.rectTransform, 22f, 22f, 8f, 8f);
            WordSentenceClickUi.AddPressFeedback(confirm.rectTransform);
            AddClick(confirm.rectTransform, CheckArrangement);
        }

        private void BuildSlot(RectTransform parent, int index, Vector2 offset)
        {
            var panel = WordSentenceClickUi.AddRoundedPanel("Presentation Slot " + index, parent, SoftPink);
            WordSentenceClickUi.Center(panel.rectTransform, new Vector2(438f, 430f), offset);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(2f, -2f);

            var slotTitle = WordSentenceClickUi.AddText(
                "Presentation Slot Title " + index,
                panel.rectTransform,
                _slotLabels[index],
                28,
                TextAnchor.MiddleCenter,
                DeepPink,
                FontStyle.Bold);
            slotTitle.resizeTextForBestFit = false;
            WordSentenceClickUi.Center(slotTitle.rectTransform, new Vector2(360f, 48f), new Vector2(0f, 166f));

            _cardImages[index] = WordSentenceClickUi.AddRoundedPanel("Presentation Card Image " + index, panel.rectTransform, Surface);
            WordSentenceClickUi.Center(_cardImages[index].rectTransform, new Vector2(330f, 220f), new Vector2(0f, 38f));
            var cardOutline = _cardImages[index].gameObject.AddComponent<Outline>();
            cardOutline.effectColor = Color.white;
            cardOutline.effectDistance = new Vector2(3f, -3f);

            _cardIcons[index] = WordSentenceClickUi.AddText(
                "Presentation Card Icon " + index,
                _cardImages[index].rectTransform,
                string.Empty,
                36,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            _cardIcons[index].resizeTextForBestFit = false;
            _cardIcons[index].lineSpacing = 0.9f;
            WordSentenceClickUi.Stretch(_cardIcons[index].rectTransform, 18f, 18f, 18f, 18f);

            _cardTitles[index] = WordSentenceClickUi.AddText(
                "Presentation Card Title " + index,
                panel.rectTransform,
                string.Empty,
                27,
                TextAnchor.MiddleCenter,
                TextDark,
                FontStyle.Bold);
            _cardTitles[index].resizeTextForBestFit = false;
            WordSentenceClickUi.Center(_cardTitles[index].rectTransform, new Vector2(350f, 42f), new Vector2(0f, -98f));

            _cardDescriptions[index] = WordSentenceClickUi.AddText(
                "Presentation Card Description " + index,
                panel.rectTransform,
                string.Empty,
                20,
                TextAnchor.MiddleCenter,
                TextSoft,
                FontStyle.Normal);
            WordSentenceClickUi.UseLightFont(_cardDescriptions[index]);
            _cardDescriptions[index].resizeTextForBestFit = true;
            _cardDescriptions[index].resizeTextMinSize = 14;
            _cardDescriptions[index].resizeTextMaxSize = 20;
            WordSentenceClickUi.Center(_cardDescriptions[index].rectTransform, new Vector2(360f, 58f), new Vector2(0f, -144f));

            AddCycleButton(panel.rectTransform, index, -1, new Vector2(-148f, -206f), "<");
            AddCycleButton(panel.rectTransform, index, 1, new Vector2(148f, -206f), ">");
        }

        private void AddCycleButton(RectTransform parent, int slotIndex, int direction, Vector2 offset, string label)
        {
            var buttonImage = WordSentenceClickUi.AddCircle("Presentation Cycle " + slotIndex + " " + label, parent, MainPink);
            WordSentenceClickUi.Center(buttonImage.rectTransform, new Vector2(58f, 58f), offset);
            var text = WordSentenceClickUi.AddText(
                "Presentation Cycle Text",
                buttonImage.rectTransform,
                label,
                34,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            text.resizeTextForBestFit = false;
            WordSentenceClickUi.Stretch(text.rectTransform, 8f, 8f, 5f, 5f);
            WordSentenceClickUi.AddPressFeedback(buttonImage.rectTransform);
            AddClick(buttonImage.rectTransform, () => CycleSlot(slotIndex, direction));
        }

        private void BuildResultPanel()
        {
            _resultPanel = WordSentenceClickUi.AddRoundedPanel("Presentation Result Panel", _root, new Color(1f, 1f, 1f, 0.96f)).gameObject;
            var rect = _resultPanel.GetComponent<RectTransform>();
            WordSentenceClickUi.Center(rect, new Vector2(620f, 300f), Vector2.zero);
            var outline = _resultPanel.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(2f, -2f);

            _resultText = WordSentenceClickUi.AddText(
                "Presentation Result Text",
                rect,
                string.Empty,
                34,
                TextAnchor.MiddleCenter,
                DeepPink,
                FontStyle.Bold);
            _resultText.resizeTextForBestFit = true;
            _resultText.resizeTextMinSize = 18;
            _resultText.resizeTextMaxSize = 34;
            WordSentenceClickUi.Stretch(_resultText.rectTransform, 42f, 42f, 34f, 34f);
            _resultPanel.SetActive(false);
        }

        private void CycleSlot(int slotIndex, int direction)
        {
            if (_finished)
            {
                return;
            }

            _selectedChoiceIndexes[slotIndex] = (_selectedChoiceIndexes[slotIndex] + direction + _choices.Length) % _choices.Length;
            RefreshSlot(slotIndex);
            _feedbackText.text = "좋아요. 발표 흐름이 자연스러운지 확인해보세요.";
        }

        private void RefreshAllSlots()
        {
            for (var i = 0; i < 3; i++)
            {
                RefreshSlot(i);
            }
        }

        private void RefreshSlot(int index)
        {
            var choice = _choices[_selectedChoiceIndexes[index]];
            if (_cardImages[index] != null)
            {
                _cardImages[index].color = choice.color;
            }

            if (_cardIcons[index] != null)
            {
                _cardIcons[index].text = choice.icon;
            }

            if (_cardTitles[index] != null)
            {
                _cardTitles[index].text = choice.title;
            }

            if (_cardDescriptions[index] != null)
            {
                _cardDescriptions[index].text = choice.description;
            }
        }

        private void CheckArrangement()
        {
            if (_finished)
            {
                return;
            }

            var correct = true;
            for (var i = 0; i < 3; i++)
            {
                if (_selectedChoiceIndexes[i] != _correctChoiceIndexes[i])
                {
                    correct = false;
                    break;
                }
            }

            Finish(
                correct,
                correct
                    ? "게임 소개, 핵심 시스템, 플레이 영상 순서가 자연스럽습니다."
                    : "발표 흐름이 어색합니다. 순서를 다시 생각해야 합니다.");
        }

        private void Finish(bool success, string detail)
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            _resultPanel.SetActive(true);
            _resultText.text = success
                ? "성공\n" + detail + "\n발표 흐름이 자연스럽게 정리되었습니다."
                : "실패\n" + detail + "\n발표 흐름이 아직 어색합니다.";
            _completeRoutine = StartCoroutine(CompleteAfterDelay(success ? "presentation_success" : "presentation_failure"));
        }

        private IEnumerator CompleteAfterDelay(string resultKey)
        {
            yield return new WaitForSeconds(CompleteDelaySeconds);
            Completed?.Invoke(resultKey);
        }

        private void UpdateHud()
        {
            if (_timerText != null)
            {
                _timerText.text = Mathf.CeilToInt(Mathf.Max(0f, _remainingTime)) + "초";
            }

            if (_timerFill != null)
            {
                var normalized = Mathf.Clamp01(_remainingTime / TimeLimitSeconds);
                _timerFill.rectTransform.anchorMax = new Vector2(normalized, 1f);
                _timerFill.color = normalized < 0.28f
                    ? new Color(1f, 0.25f, 0.28f, 1f)
                    : MainPink;
            }
        }

        private static void AddClick(RectTransform target, Action action)
        {
            var button = target.GetComponent<Button>() ?? target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action?.Invoke());
        }

        private void ClearChildren()
        {
            if (_completeRoutine != null)
            {
                StopCoroutine(_completeRoutine);
                _completeRoutine = null;
            }

            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private readonly struct PresentationChoice
        {
            public readonly string title;
            public readonly string icon;
            public readonly string description;
            public readonly Color color;

            public PresentationChoice(string title, string icon, string description, Color color)
            {
                this.title = title;
                this.icon = icon;
                this.description = description;
                this.color = color;
            }
        }
    }
}
