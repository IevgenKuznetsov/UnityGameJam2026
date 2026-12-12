using System;
using System.Collections.Generic;
using Core.AudioManager;
using Cysharp.Threading.Tasks;
using Features.Gestures;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Features.Dices
{
    public class Dice : MonoBehaviour
    {
        public event Action<DiceFaceType> OnDiceRollFinished;

        private static readonly int AuraColorId = Shader.PropertyToID("_AuraColor");
        private static readonly int AuraIntensityId = Shader.PropertyToID("_AuraIntensity");

        [SerializeField] private List<DiceFace> _faces;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private DiceFaceArtHolder _art;
        [SerializeField] private Renderer _diceRenderer;
        [SerializeField] private AuraSettings _auraSettings;
        [SerializeField] private string _rollSoundName = "Dice_Roll";
        [SerializeField] private float _auraTransitionDuration = 0.4f;

        [SerializeField] private float _fallMinY = 0f;
        [SerializeField] private float _resetHeightAboveZone = 5f;

        private DiceFaceType _currentFace;
        private DiceConfig _config;
        private AudioManager _audioManager;
        private bool _hasPlayedCollisionSound;
        private MaterialPropertyBlock _propBlock;
        private Vector3 _resetPosition;

        public DiceFaceType CurrentFace => _currentFace;
        public Rigidbody Rigidbody => _rigidbody;
        public DiceConfig Config => _config;
        public DiceFaceArtHolder Art => _art;

        public void SetAudioManager(AudioManager audioManager)
        {
            _audioManager = audioManager;
        }

        public void SetResetPosition(Vector3 rollZoneCenter)
        {
            _resetPosition = new Vector3(rollZoneCenter.x, rollZoneCenter.y + _resetHeightAboveZone, rollZoneCenter.z);
        }

        public void InitializeDice(DiceConfig config)
        {
            _config = config;
            _propBlock = new MaterialPropertyBlock();
            for (int i = 0; i < _faces.Count; i++)
            {
                var faceType = config.FaceConfigs[i].DiceFaceType;
                _faces[i].SetDiceFace(faceType, _art.GetFace(faceType));
                _faces[i].SetWeight(config.FaceConfigs[i].FaceWeight);
            }
            RandomizeRotation();
            CalculateCenterOfMass();
            SetAuraImmediate(AuraPreset.Default);
        }

        /// <summary>
        /// Adds LuckChangeOfWeight to each face's weight, clamped to the config's weight range.
        /// </summary>
        public void ApplyBless()
        {
            ApplyWeightShift(1f);
        }

        /// <summary>
        /// Subtracts LuckChangeOfWeight from each face's weight, clamped to the config's weight range.
        /// </summary>
        public void ApplyCurse()
        {
            ApplyWeightShift(-1f);
        }

        /// <summary>
        /// Applies a vertical force + random torque to re-roll this dice in place.
        /// </summary>
        public async UniTask KickDice(Vector3 direction, float force, float torque)
        {
            _hasPlayedCollisionSound = false;
            _rigidbody.isKinematic = false;
            _rigidbody.AddForce(direction * force, ForceMode.Impulse);
            _rigidbody.AddTorque(Random.insideUnitSphere * torque, ForceMode.Impulse);
            await WaitForSettleAndDetectFace();
        }

        private void ApplyWeightShift(float sign)
        {
            if (_config == null) return;
            var range = _config.WeightRange;

            for (int i = 0; i < _faces.Count; i++)
            {
                var cfg = _config.FaceConfigs[i];
                float newWeight = _faces[i].FaceWeight + cfg.LuckChangeOfWeight * sign;
                newWeight = Mathf.Clamp(newWeight, range.x, range.y);
                _faces[i].SetWeight(newWeight);
            }
            CalculateCenterOfMass();
        }

        private void CalculateCenterOfMass()
        {
            Vector3 centerOfMass = Vector3.zero;
            float totalWeight = 0f;
            foreach (var face in _faces)
            {
                centerOfMass += face.transform.localPosition * face.FaceWeight;
                totalWeight += face.FaceWeight;
            }
            _rigidbody.centerOfMass = totalWeight > 0f ? centerOfMass / totalWeight : Vector3.zero;
        }

        public async UniTask ThrowDiceToward(Vector3 targetPosition, float force, float torque)
        {
            _hasPlayedCollisionSound = false;
            var direction = (targetPosition - transform.position).normalized;
            _rigidbody.isKinematic = false;
            _rigidbody.AddForce(direction * force, ForceMode.Impulse);
            _rigidbody.AddTorque(Random.insideUnitSphere * torque, ForceMode.Impulse);
            await WaitForSettleAndDetectFace();
        }

        /// <summary>
        /// Returns the current top face without waiting for settle. Used for live UI updates.
        /// </summary>
        public DiceFaceType GetTopFaceLive()
        {
            return GetTopDiceFace();
        }

        public void RandomizeRotation()
        {
            transform.rotation = Random.rotation;
        }

        private async UniTask WaitForSettleAndDetectFace()
        {
            await UniTask.Yield();
            while (!_rigidbody.IsSleeping())
            {
                await UniTask.Yield();
            }

            _currentFace = GetTopDiceFace();
            OnDiceRollFinished?.Invoke(_currentFace);
        }

        private DiceFaceType GetTopDiceFace()
        {
            var topFace = DiceFaceType.Unset;
            var topHeight = float.MinValue;
            foreach (var diceFace in _faces)
                if (diceFace.transform.position.y > topHeight)
                {
                    topFace = diceFace.Face;
                    topHeight = diceFace.transform.position.y;
                }

            return topFace;
        }

        // --- Aura ---

        public async UniTask SetAura(AuraPreset preset)
        {
            if (_diceRenderer == null || _auraSettings == null) return;

            var config = _auraSettings.Get(preset);
            var targetColor = config.Color;
            var targetIntensity = config.Intensity;

            _diceRenderer.GetPropertyBlock(_propBlock);
            var startColor = _propBlock.GetColor(AuraColorId);
            var startIntensity = _propBlock.GetFloat(AuraIntensityId);

            var elapsed = 0f;
            while (elapsed < _auraTransitionDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / _auraTransitionDuration);
                ApplyAuraValues(Color.Lerp(startColor, targetColor, t), Mathf.Lerp(startIntensity, targetIntensity, t));
                await UniTask.Yield();
            }

            ApplyAuraValues(targetColor, targetIntensity);
        }

        public void SetAuraImmediate(AuraPreset preset)
        {
            if (_diceRenderer == null || _auraSettings == null) return;
            var config = _auraSettings.Get(preset);
            ApplyAuraValues(config.Color, config.Intensity);
        }

        public async UniTask ResetAura()
        {
            await SetAura(AuraPreset.Default);
        }

        private void ApplyAuraValues(Color color, float intensity)
        {
            _propBlock.SetColor(AuraColorId, color);
            _propBlock.SetFloat(AuraIntensityId, intensity);
            _diceRenderer.SetPropertyBlock(_propBlock);
        }

        private void FixedUpdate()
        {
            if (transform.position.y < _fallMinY)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
                transform.position = _resetPosition;
                RandomizeRotation();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_hasPlayedCollisionSound) return;
            _hasPlayedCollisionSound = true;
            _audioManager?.PlaySound(_rollSoundName);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            foreach (var face in _faces)
            {
                Gizmos.DrawLine(face.transform.position, face.transform.position + face.transform.forward * face.FaceWeight);
            }
            Gizmos.DrawWireSphere(transform.position + _rigidbody.centerOfMass, 0.2f);
        }
    }

}
