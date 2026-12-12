using UnityEngine;

namespace Features.EnemyFace
{
    public class EnemyFaceController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _faceRenderer;
        [SerializeField] private EnemyFaceArtHolder _faceArt;
        [SerializeField] private Transform _enemyBody;

        [Header("Face Shake (during monologue)")]
        [SerializeField] private float _faceShakeAmplitude = 2f;
        [SerializeField] private float _faceShakeSpeed = 12f;

        [Header("Body Breathing")]
        [SerializeField] private float _breathAmplitude = 0.02f;
        [SerializeField] private float _breathSpeed = 1.5f;

        private EnemyEmotion _currentEmotion = EnemyEmotion.Neutral;
        private bool _isTalking;
        private Vector3 _faceBasePos;
        private Vector3 _bodyBasePos;

        public EnemyEmotion CurrentEmotion => _currentEmotion;

        private void Awake()
        {
            SetEmotion(EnemyEmotion.Neutral);
            _faceBasePos = _faceRenderer.transform.localPosition;
            if (_enemyBody != null)
                _bodyBasePos = _enemyBody.localPosition;
        }

        private void Update()
        {
            AnimateFaceShake();
            AnimateBodyBreathing();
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

        public void SetTalking(bool talking)
        {
            _isTalking = talking;

            if (!talking)
                _faceRenderer.transform.localPosition = _faceBasePos;
        }

        private void AnimateFaceShake()
        {
            if (!_isTalking) return;

            var t = Time.time * _faceShakeSpeed;
            var offsetX = Mathf.Sin(t) * _faceShakeAmplitude / 100f;
            var offsetY = Mathf.Cos(t * 1.7f) * _faceShakeAmplitude * 0.6f / 100f;
            _faceRenderer.transform.localPosition = _faceBasePos + new Vector3(offsetX, offsetY, 0f);
        }

        private void AnimateBodyBreathing()
        {
            if (_enemyBody == null) return;

            var offset = Mathf.Sin(Time.time * _breathSpeed) * _breathAmplitude;
            _enemyBody.localPosition = _bodyBasePos + new Vector3(0f, offset, 0f);
        }
    }
}
