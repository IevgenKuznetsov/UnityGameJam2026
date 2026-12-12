using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.EnemyFace
{
    [Serializable]
    public class EmotionSpriteEntry
    {
        [HorizontalGroup("Row"), LabelWidth(80)]
        [SerializeField] private EnemyEmotion _emotion;

        [HorizontalGroup("Row"), PreviewField(50, ObjectFieldAlignment.Right), HideLabel]
        [SerializeField] private Sprite _sprite;

        public EnemyEmotion Emotion => _emotion;
        public Sprite Sprite => _sprite;
    }

    [CreateAssetMenu(fileName = "EnemyFaceArtHolder", menuName = "Data/EnemyFaceArtHolder")]
    public class EnemyFaceArtHolder : ScriptableObject
    {
        [SerializeField, ListDrawerSettings(ShowFoldout = false)]
        private List<EmotionSpriteEntry> _emotionSprites = new List<EmotionSpriteEntry>();

        private Dictionary<EnemyEmotion, Sprite> _lookup;

        public Sprite Get(EnemyEmotion emotion)
        {
            BuildLookup();
            return _lookup.TryGetValue(emotion, out var sprite) ? sprite : null;
        }

        private void BuildLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<EnemyEmotion, Sprite>();
            foreach (var entry in _emotionSprites)
                _lookup[entry.Emotion] = entry.Sprite;
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}
