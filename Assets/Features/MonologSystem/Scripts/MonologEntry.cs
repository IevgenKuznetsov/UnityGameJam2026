using System;
using Features.EnemyFace;
using UnityEngine;

namespace Features.MonologSystem
{
    [Serializable]
    public class MonologEntry
    {
        [SerializeField] private string _monologId;
        [SerializeField] private EnemyEmotion _emotion;
        [SerializeField] private EnemyEmotion _resetEmotion;
        [SerializeField] [TextArea(2, 5)] private string _textEN;
        [SerializeField] [TextArea(2, 5)] private string _textUK;

        public string MonologId => _monologId;
        public EnemyEmotion Emotion => _emotion;
        public EnemyEmotion ResetEmotion => _resetEmotion;

        public string GetText(string locale)
        {
            return locale == "UK" ? _textUK : _textEN;
        }

        public void SetData(string monologId, EnemyEmotion emotion, EnemyEmotion resetEmotion,
            string textEN, string textUK)
        {
            _monologId = monologId;
            _emotion = emotion;
            _resetEmotion = resetEmotion;
            _textEN = textEN;
            _textUK = textUK;
        }
    }
}
