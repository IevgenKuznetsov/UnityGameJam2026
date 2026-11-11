using UnityEngine;

namespace Features.EnemyFace
{
    public class EnemyFaceController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _faceRenderer;
        [SerializeField] private EnemyFaceArtHolder _faceArt;

        private EnemyEmotion _currentEmotion = EnemyEmotion.Neutral;

        public EnemyEmotion CurrentEmotion => _currentEmotion;

        private void Awake()
        {
            SetEmotion(EnemyEmotion.Neutral);
        }

        public void SetEmotion(EnemyEmotion emotion)
        {
            _currentEmotion = emotion;
            var sprite = _faceArt.Get(emotion);
            if (sprite != null)
            {
                _faceRenderer.sprite = sprite;
                _faceRenderer.enabled = true;
            }
        }
    }
}
