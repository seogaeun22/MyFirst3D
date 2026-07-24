using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyFirst3D.InteractiveNovel.Voice
{
    [DefaultExecutionOrder(10000)]
    public sealed class SttTestSceneIsolation : MonoBehaviour
    {
        [SerializeField] private bool removeWordSentencePrototypeUi = true;

        private const string SttSceneName = "STTWhisperTest";
        private const string WordSentenceRootName = "[Word Sentence Click Prototype]";
        private const string WordSentenceEventSystemName = "[Word Sentence Click EventSystem]";
        private int _remainingCleanupFrames;

        private void OnEnable()
        {
            _remainingCleanupFrames = 5;
        }

        private void LateUpdate()
        {
            if (!removeWordSentencePrototypeUi ||
                _remainingCleanupFrames <= 0 ||
                SceneManager.GetActiveScene().name != SttSceneName)
            {
                return;
            }

            _remainingCleanupFrames--;
            HideAndDestroy(WordSentenceRootName);
            HideAndDestroy(WordSentenceEventSystemName);
        }

        private static void HideAndDestroy(string objectName)
        {
            var target = GameObject.Find(objectName);
            if (target == null)
            {
                return;
            }

            target.SetActive(false);
            Destroy(target);
        }
    }
}
