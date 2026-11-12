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
        [SerializeField] [TextArea(2, 5)] private string _text;

        public string MonologId => _monologId;
        public EnemyEmotion Emotion => _emotion;
        public EnemyEmotion ResetEmotion => _resetEmotion;
        public string Text => _text;
    }
}
