using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace Features.LuckyNumber
{
    public class LuckyNumberDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _text;
        [SerializeField] private Light _light;
        [SerializeField] private ParticleSystem _particles;

        [Header("Animation Settings")]
        [SerializeField] private float _overshootScale = 1.2f;
        [SerializeField] private float _overshootDuration = 0.3f;
        [SerializeField] private float _settleDuration = 0.1f;
        [SerializeField] private float _targetLightIntensity = 2f;
        [SerializeField] private float _pulseAmplitude = 0.3f;
        [SerializeField] private float _pulsePeriod = 1.5f;

        private CancellationTokenSource _pulseCts;

        private void OnDisable()
        {
            StopPulsing();
        }

        public async UniTask Show(int number)
        {
            _text.text = number.ToString();
            gameObject.SetActive(true);
            transform.localScale = Vector3.zero;
            _light.intensity = 0f;

            // Scale up with overshoot
            await LerpScale(Vector3.zero, Vector3.one * _overshootScale, _overshootDuration);
            await LerpScale(Vector3.one * _overshootScale, Vector3.one, _settleDuration);

            // Fire particle burst
            _particles.Play();

            // Start continuous pulse
            StartPulsing();
        }

        public async UniTask Hide()
        {
            StopPulsing();
            await LerpScale(transform.localScale, Vector3.zero, _settleDuration);
            _light.intensity = 0f;
            gameObject.SetActive(false);
        }

        private async UniTask LerpScale(Vector3 from, Vector3 to, float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(from, to, t);
                _light.intensity = Mathf.Lerp(0f, _targetLightIntensity, t);
                await UniTask.Yield(destroyCancellationToken);
            }
            transform.localScale = to;
        }

        private void StartPulsing()
        {
            StopPulsing();
            _pulseCts = new CancellationTokenSource();
            PulseLoop(_pulseCts.Token).Forget();
        }

        private void StopPulsing()
        {
            _pulseCts?.Cancel();
            _pulseCts?.Dispose();
            _pulseCts = null;
        }

        private async UniTaskVoid PulseLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                var t = Time.time * (2f * Mathf.PI / _pulsePeriod);
                _light.intensity = _targetLightIntensity + Mathf.Sin(t) * _pulseAmplitude;
                await UniTask.Yield(ct);
            }
        }
    }
}
