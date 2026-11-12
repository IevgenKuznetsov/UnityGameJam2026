using TMPro;
using UnityEngine;

namespace Features.MonologSystem
{
    public class MonologBubble : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _textMesh;
        [SerializeField] private GameObject _bubbleContainer;

        private void Awake()
        {
            Hide();
        }

        public void Show(string text)
        {
            _textMesh.text = text;
            _textMesh.ForceMeshUpdate();
            _textMesh.maxVisibleWords = 0;
            _bubbleContainer.SetActive(true);
        }

        public void RevealNextWord()
        {
            _textMesh.maxVisibleWords++;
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

        public void Hide()
        {
            _bubbleContainer.SetActive(false);
        }
    }
}
