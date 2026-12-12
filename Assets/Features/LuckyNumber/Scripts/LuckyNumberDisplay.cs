using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Features.LuckyNumber
{
    public class LuckyNumberDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _text;
        [SerializeField] private Light _light;
        [SerializeField] private ParticleSystem _particles;

        [Header("Appear / Disappear")]
        [SerializeField] private float _appearDuration = 0.5f;
        [SerializeField] private float _totalRotation = 360f;
        [SerializeField] private float _overshootScale = 1.15f;
        [SerializeField] private float _overshootDuration = 0.12f;
        [SerializeField] private float _settleDuration = 0.08f;
        [SerializeField] private float _targetLightIntensity = 2f;

        [Header("Idle Jelly")]
        [SerializeField] private float _jellyScaleAmplitude = 0.06f;
        [SerializeField] private float _jellyScaleSpeed = 2.5f;
        [SerializeField] private float _jellyPositionAmplitude = 0.04f;
        [SerializeField] private float _jellyPositionSpeed = 1.8f;
        [SerializeField] private float _jellySquashStretch = 0.04f;
        [SerializeField] private float _jellySquashSpeed = 3.2f;
        [SerializeField] private float _lightPulseAmplitude = 0.3f;

        private Sequence _appearSequence;
        private Sequence _idleSequence;
        private Sequence _disappearSequence;
        private Vector3 _restPosition;
        private Quaternion _restRotation;

        private void OnDisable()
        {
            KillAllTweens();
        }

        private void OnDestroy()
        {
            KillAllTweens();
        }

        /// <summary>
        /// Mode 1: Number spins in from zero scale with rotation, then enters idle.
        /// </summary>
        public async UniTask Appear(int number)
        {
            KillAllTweens();

            _text.text = number.ToString();
            gameObject.SetActive(true);

            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;

            transform.localScale = Vector3.zero;
            transform.localRotation = _restRotation;
            _light.intensity = 0f;

            var endRotation = _restRotation * Quaternion.Euler(0f, 0f, _totalRotation);

            _appearSequence = DOTween.Sequence()
                // Spin + scale + light up together
                .Append(transform.DOScale(Vector3.one, _appearDuration).SetEase(Ease.OutCubic))
                .Join(transform.DOLocalRotateQuaternion(endRotation, _appearDuration).SetEase(Ease.OutCubic))
                .Join(_light.DOIntensity(_targetLightIntensity, _appearDuration).SetEase(Ease.OutCubic))
                // Overshoot pop
                .Append(transform.DOScale(Vector3.one * _overshootScale, _overshootDuration).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(Vector3.one, _settleDuration).SetEase(Ease.InQuad))
                // Snap rotation back to rest (full 360 = visually same)
                .AppendCallback(() => transform.localRotation = _restRotation)
                .AppendCallback(() => _particles.Play())
                .SetTarget(gameObject)
                .SetLink(gameObject);

            await UniTask.WaitWhile(() => _appearSequence != null && _appearSequence.IsActive() && !_appearSequence.IsComplete());

            _appearSequence = null;
            StartIdle();
        }

        /// <summary>
        /// Mode 3: Reverse of appear — spins out to zero scale, then deactivates.
        /// </summary>
        public async UniTask Disappear()
        {
            KillAllTweens();

            transform.localPosition = _restPosition;
            transform.localRotation = _restRotation;
            transform.localScale = Vector3.one;

            var endRotation = _restRotation * Quaternion.Euler(0f, 0f, -_totalRotation);

            _disappearSequence = DOTween.Sequence()
                // Slight pop before spinning out
                .Append(transform.DOScale(Vector3.one * _overshootScale, _settleDuration).SetEase(Ease.OutQuad))
                // Reverse spin + shrink + light down
                .Append(transform.DOScale(Vector3.zero, _appearDuration).SetEase(Ease.InCubic))
                .Join(transform.DOLocalRotateQuaternion(endRotation, _appearDuration).SetEase(Ease.InCubic))
                .Join(_light.DOIntensity(0f, _appearDuration).SetEase(Ease.InCubic))
                .AppendCallback(() => gameObject.SetActive(false))
                .SetTarget(gameObject)
                .SetLink(gameObject);

            await UniTask.WaitWhile(() => _disappearSequence != null && _disappearSequence.IsActive() && !_disappearSequence.IsComplete());

            _disappearSequence = null;
        }

        /// <summary>
        /// Mode 2: Jelly idle — squash/stretch loops, position shake, light pulse.
        /// </summary>
        private void StartIdle()
        {
            KillIdle();

            float scaleDuration = 1f / _jellyScaleSpeed;
            float squashDuration = 1f / _jellySquashSpeed;
            float positionDuration = 1f / _jellyPositionSpeed;

            _idleSequence = DOTween.Sequence();

            // Squash/stretch: scale X+Z up while Y down, then reverse
            var squashOut = new Vector3(
                1f + _jellySquashStretch + _jellyScaleAmplitude,
                1f - _jellySquashStretch + _jellyScaleAmplitude,
                1f + _jellySquashStretch + _jellyScaleAmplitude
            );
            var squashIn = new Vector3(
                1f - _jellySquashStretch - _jellyScaleAmplitude,
                1f + _jellySquashStretch - _jellyScaleAmplitude,
                1f - _jellySquashStretch - _jellyScaleAmplitude
            );

            _idleSequence
                // Jelly scale loop
                .Append(transform.DOScale(squashOut, squashDuration).SetEase(Ease.InOutSine))
                .Append(transform.DOScale(squashIn, squashDuration).SetEase(Ease.InOutSine))
                .Append(transform.DOScale(Vector3.one, scaleDuration * 0.5f).SetEase(Ease.InOutSine))
                // Position wobble
                .Join(transform.DOLocalMove(
                    _restPosition + new Vector3(_jellyPositionAmplitude, _jellyPositionAmplitude, 0f),
                    positionDuration).SetEase(Ease.InOutSine))
                .Append(transform.DOLocalMove(
                    _restPosition + new Vector3(-_jellyPositionAmplitude, -_jellyPositionAmplitude, 0f),
                    positionDuration).SetEase(Ease.InOutSine))
                .Append(transform.DOLocalMove(_restPosition, positionDuration * 0.5f).SetEase(Ease.InOutSine))
                // Light pulse
                .Join(_light.DOIntensity(_targetLightIntensity + _lightPulseAmplitude, positionDuration)
                    .SetEase(Ease.InOutSine))
                .Append(_light.DOIntensity(_targetLightIntensity - _lightPulseAmplitude, positionDuration)
                    .SetEase(Ease.InOutSine))
                .Append(_light.DOIntensity(_targetLightIntensity, positionDuration * 0.5f)
                    .SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart)
                .SetTarget(gameObject)
                .SetLink(gameObject);
        }

        private void KillIdle()
        {
            if (_idleSequence != null && _idleSequence.IsActive())
            {
                _idleSequence.Kill();
            }
            _idleSequence = null;

            transform.localScale = Vector3.one;
            transform.localPosition = _restPosition;
        }

        private void KillAllTweens()
        {
            if (_appearSequence != null && _appearSequence.IsActive())
                _appearSequence.Kill();
            _appearSequence = null;

            if (_disappearSequence != null && _disappearSequence.IsActive())
                _disappearSequence.Kill();
            _disappearSequence = null;

            KillIdle();
        }
    }
}
