using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyFirst3D.InteractiveNovel.Voice
{
    [DefaultExecutionOrder(10000)]
    public sealed class SttTestSceneIsolation : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "";
        [SerializeField] private bool removeWordSentencePrototypeUi = true;

        private const string WordSentenceRootName = "[Word Sentence Click Prototype]";
        private const string WordSentenceEventSystemName = "[Word Sentence Click EventSystem]";
        private int _remainingCleanupFrames;

        private void OnEnable()
        {
            _remainingCleanupFrames = 5;
        }

        private void LateUpdate()
        {
            var activeSceneName = SceneManager.GetActiveScene().name;
            if (!removeWordSentencePrototypeUi ||
                _remainingCleanupFrames <= 0 ||
                (!string.IsNullOrWhiteSpace(targetSceneName) && activeSceneName != targetSceneName))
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
