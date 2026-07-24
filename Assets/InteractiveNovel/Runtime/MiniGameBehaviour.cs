using System;
using UnityEngine;

namespace MyFirst3D.InteractiveNovel
{
    public abstract class MiniGameBehaviour : MonoBehaviour
    {
        public event Action<string> Completed;

        private bool _completed;

        public void Begin()
        {
            _completed = false;
            OnBegin();
        }

        protected abstract void OnBegin();

        protected void Complete(string resultKey)
        {
            Debug.Assert(!_completed, $"{name}: 미니게임 결과를 두 번 전달했습니다.");
            Debug.Assert(!string.IsNullOrWhiteSpace(resultKey), $"{name}: 미니게임 결과 키가 비어 있습니다.");

            if (_completed || string.IsNullOrWhiteSpace(resultKey))
            {
                return;
            }

            _completed = true;
            Completed?.Invoke(resultKey);
        }
    }
}
