using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Features.MonologSystem
{
    public class MonologBubble : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _textMesh;
        [SerializeField] private GameObject _bubbleContainer;

        private UniTaskCompletionSource _clickTcs;

        private void Awake()
        {
            Hide();
        }

        private void Update()
        {
            if (_clickTcs != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                _clickTcs.TrySetResult();
        }

        public void Show(string text)
        {
            _bubbleContainer.SetActive(true);
            _textMesh.text = text;
            _textMesh.maxVisibleCharacters = 0;
            _textMesh.ForceMeshUpdate();
        }

        public void RevealWord(int wordIndex)
        {
            var info = _textMesh.textInfo.wordInfo[wordIndex];
            _textMesh.maxVisibleCharacters = info.lastCharacterIndex + 1;
        }

        public int GetTotalWordCount()
        {
            return _textMesh.textInfo.wordCount;
        }

        public string GetWord(int index)
        {
            var wordInfo = _textMesh.textInfo.wordInfo;
            if (index < 0 || index >= _textMesh.textInfo.wordCount)
                return string.Empty;

            var info = wordInfo[index];
            if (info.characterCount == 0)
                return string.Empty;

            return _textMesh.text.Substring(info.firstCharacterIndex, info.characterCount);
        }

        public async UniTask WaitForClick(CancellationToken ct, float timeoutSeconds = 0f)
        {
            _clickTcs = new UniTaskCompletionSource();
            await using (ct.Register(() => _clickTcs.TrySetCanceled()))
            {
                if (timeoutSeconds > 0f)
                {
                    var clickTask = _clickTcs.Task;
                    var delayTask = UniTask.Delay(
                        System.TimeSpan.FromSeconds(timeoutSeconds), cancellationToken: ct);
                    await UniTask.WhenAny(clickTask, delayTask);
                }
                else
                {
                    await _clickTcs.Task;
                }
            }
            _clickTcs = null;
        }

        public void Hide()
        {
            _clickTcs = null;
            _bubbleContainer.SetActive(false);
        }
    }
}
