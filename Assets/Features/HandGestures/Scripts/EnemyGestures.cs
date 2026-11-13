using System.Threading;
using Core.AudioManager;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.Gestures
{
    public class EnemyGestures : MonoBehaviour
    {
        private static readonly int AuraColorId = Shader.PropertyToID("_AuraColor");
        private static readonly int AuraIntensityId = Shader.PropertyToID("_AuraIntensity");

        [Header("Gesture Sprites")]
        [SerializeField] private SpriteRenderer _waveGesture;
        [SerializeField] private SpriteRenderer _fingerUpGesture;
        [SerializeField] private SpriteRenderer _openHandGesture;
        [SerializeField] private SpriteRenderer _fistGesture;
        [SerializeField] private SpriteRenderer _throwGesture;

        [Header("Aura")]
        [SerializeField] private AuraSettings _auraSettings;
        [SerializeField] private Material _handMaterial;
        [SerializeField] private Material _enemyBodyMaterial;

        [Header("Animation Settings")]
        [SerializeField] private float _waveAmplitude = 0.15f;
        [SerializeField] private float _waveSpeed = 3f;
        [SerializeField] private float _fingerUpDistance = 0.2f;
        [SerializeField] private float _fingerUpDuration = 0.3f;
        [SerializeField] private float _shakeAmplitude = 0.05f;
        [SerializeField] private float _shakeSpeed = 25f;
        [SerializeField] private float _throwUpDistance = 0.25f;
        [SerializeField] private float _throwUpDuration = 0.2f;
        [SerializeField] private float _auraTransitionDuration = 0.4f;

        [Header("Idle Sway")]
        [SerializeField] private float _swayAmplitude = 0.03f;
        [SerializeField] private float _swaySpeed = 1.2f;

        [Header("Audio")]
        [SerializeField] private string _diceShuffleSoundName = "DiceShuffle";

        private GestureType _activeGesture = GestureType.Idle;
        private CancellationTokenSource _gestureCts;
        private CancellationTokenSource _auraCts;
        private CancellationTokenSource _swayCts;
        private AudioManager _audioManager;

        private MaterialPropertyBlock _handPropBlock;
        private MaterialPropertyBlock _bodyPropBlock;
        private Vector3 _swayBasePos;

        private void Awake()
        {
            _handPropBlock = new MaterialPropertyBlock();
            _bodyPropBlock = new MaterialPropertyBlock();
            _swayBasePos = transform.localPosition;
            HideAllGestures();
            ApplyAuraImmediate(AuraPreset.Default);
        }

        public void Initialize(AudioManager audioManager)
        {
            _audioManager = audioManager;
        }

        public async UniTask SetGesture(GestureType gesture)
        {
            if (_activeGesture == gesture) return;

            StopGestureAnimation();
            HideAllGestures();

            _activeGesture = gesture;
            _gestureCts = new CancellationTokenSource();
            var ct = _gestureCts.Token;

            if (gesture != GestureType.Idle)
                StartSway();
            else
                StopSway();

            switch (gesture)
            {
                case GestureType.Wave:
                    _waveGesture.gameObject.SetActive(true);
                    RunWaveLoop(ct).Forget();
                    break;

                case GestureType.FingerUp:
                    _fingerUpGesture.gameObject.SetActive(true);
                    await AnimateUp(_fingerUpGesture.transform, _fingerUpDistance, _fingerUpDuration, ct);
                    break;

                case GestureType.OpenHand:
                    _openHandGesture.gameObject.SetActive(true);
                    break;

                case GestureType.Fist:
                    _fistGesture.gameObject.SetActive(true);
                    RunShakeLoop(ct).Forget();
                    PlayShuffleSound();
                    break;

                case GestureType.Throw:
                    _throwGesture.gameObject.SetActive(true);
                    await AnimateUp(_throwGesture.transform, _throwUpDistance, _throwUpDuration, ct);
                    break;

                case GestureType.Idle:
                default:
                    break;
            }
        }

        public async UniTask SetAura(AuraPreset preset)
        {
            _auraCts?.Cancel();
            _auraCts = new CancellationTokenSource();
            await TransitionAura(preset, _auraCts.Token);
        }

        public void SetAuraImmediate(AuraPreset preset)
        {
            _auraCts?.Cancel();
            ApplyAuraImmediate(preset);
        }

        public async UniTask ResetAura()
        {
            await SetAura(AuraPreset.Default);
        }

        private void HideAllGestures()
        {
            _waveGesture.gameObject.SetActive(false);
            _fingerUpGesture.gameObject.SetActive(false);
            _openHandGesture.gameObject.SetActive(false);
            _fistGesture.gameObject.SetActive(false);
            _throwGesture.gameObject.SetActive(false);
            StopShuffleSound();
        }

        private void StopGestureAnimation()
        {
            _gestureCts?.Cancel();
            _gestureCts?.Dispose();
            _gestureCts = null;

            // Reset local positions for sprites that were animated
            ResetLocalY(_waveGesture.transform);
            ResetLocalY(_fingerUpGesture.transform);
            ResetLocalY(_fistGesture.transform);
            ResetLocalY(_throwGesture.transform);
        }

        private static void ResetLocalY(Transform t)
        {
            var pos = t.localPosition;
            pos.y = 0f;
            t.localPosition = pos;
        }

        // --- Gesture Animations ---

        private async UniTaskVoid RunWaveLoop(CancellationToken ct)
        {
            var t = _waveGesture.transform;
            var basePos = t.localPosition;

            while (!ct.IsCancellationRequested)
            {
                var offset = Mathf.Sin(Time.time * _waveSpeed) * _waveAmplitude;
                t.localPosition = basePos + new Vector3(offset, 0f, 0f);
                await UniTask.Yield(ct);
            }

            t.localPosition = basePos;
        }

        private async UniTask AnimateUp(Transform t, float distance, float duration, CancellationToken ct)
        {
            var startPos = t.localPosition;
            var targetPos = startPos + new Vector3(0f, distance, 0f);
            var elapsed = 0f;

            while (elapsed < duration && !ct.IsCancellationRequested)
            {
                elapsed += Time.deltaTime;
                var progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                t.localPosition = Vector3.Lerp(startPos, targetPos, progress);
                await UniTask.Yield(ct);
            }

            if (!ct.IsCancellationRequested)
                t.localPosition = targetPos;
        }

        private async UniTaskVoid RunShakeLoop(CancellationToken ct)
        {
            var t = _fistGesture.transform;
            var basePos = t.localPosition;

            while (!ct.IsCancellationRequested)
            {
                var offsetX = Mathf.Sin(Time.time * _shakeSpeed) * _shakeAmplitude;
                var offsetY = Mathf.Cos(Time.time * _shakeSpeed * 1.3f) * _shakeAmplitude * 0.7f;
                t.localPosition = basePos + new Vector3(offsetX, offsetY, 0f);
                await UniTask.Yield(ct);
            }

            t.localPosition = basePos;
        }

        // --- Idle Sway ---

        private void StartSway()
        {
            StopSway();
            _swayCts = new CancellationTokenSource();
            RunSwayLoop(_swayCts.Token).Forget();
        }

        private void StopSway()
        {
            _swayCts?.Cancel();
            _swayCts?.Dispose();
            _swayCts = null;
            transform.localPosition = _swayBasePos;
        }

        private async UniTaskVoid RunSwayLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                var t = Time.time * _swaySpeed;
                var offsetX = Mathf.Sin(t) * _swayAmplitude;
                var offsetY = Mathf.Sin(t * 0.7f) * _swayAmplitude * 0.5f;
                transform.localPosition = _swayBasePos + new Vector3(offsetX, offsetY, 0f);
                await UniTask.Yield(ct);
            }

            transform.localPosition = _swayBasePos;
        }

        // --- Aura ---

        private async UniTask TransitionAura(AuraPreset preset, CancellationToken ct)
        {
            var config = _auraSettings.Get(preset);
            var targetColor = config.Color;
            var targetIntensity = config.Intensity;

            GetCurrentAuraValues(out var startColor, out var startIntensity);

            var elapsed = 0f;
            while (elapsed < _auraTransitionDuration && !ct.IsCancellationRequested)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / _auraTransitionDuration);

                var color = Color.Lerp(startColor, targetColor, t);
                var intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
                ApplyAuraValues(color, intensity);

                await UniTask.Yield(ct);
            }

            if (!ct.IsCancellationRequested)
                ApplyAuraValues(targetColor, targetIntensity);
        }

        private void ApplyAuraImmediate(AuraPreset preset)
        {
            var config = _auraSettings.Get(preset);
            ApplyAuraValues(config.Color, config.Intensity);
        }

        private void ApplyAuraValues(Color color, float intensity)
        {
            _handPropBlock.SetColor(AuraColorId, color);
            _handPropBlock.SetFloat(AuraIntensityId, intensity);

            _bodyPropBlock.SetColor(AuraColorId, color);
            _bodyPropBlock.SetFloat(AuraIntensityId, intensity);

            // Apply via the shared materials so both hand and body update
            _handMaterial.SetColor(AuraColorId, color);
            _handMaterial.SetFloat(AuraIntensityId, intensity);

            _enemyBodyMaterial.SetColor(AuraColorId, color);
            _enemyBodyMaterial.SetFloat(AuraIntensityId, intensity);
        }

        private void GetCurrentAuraValues(out Color color, out float intensity)
        {
            color = _handMaterial.GetColor(AuraColorId);
            intensity = _handMaterial.GetFloat(AuraIntensityId);
        }

        // --- Audio ---

        private void PlayShuffleSound()
        {
            _audioManager?.PlaySound(_diceShuffleSoundName);
        }

        private void StopShuffleSound()
        {
            // Shuffle sound is looped — stop it when fist gesture ends
        }

        private void OnDestroy()
        {
            _gestureCts?.Cancel();
            _gestureCts?.Dispose();
            _auraCts?.Cancel();
            _auraCts?.Dispose();
            _swayCts?.Cancel();
            _swayCts?.Dispose();
        }
    }
}
