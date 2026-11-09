using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Features.Dices
{
    public class Dice : MonoBehaviour
    {
        public event Action<DiceFaceType> OnDiceRollFinished;

        [SerializeField] private List<DiceFace> _faces;
        [SerializeField] private Rigidbody _rigidbody;

        [SerializeField] private DiceFaceArtHolder _art;
        [SerializeField] private DiceConfig _defaultConfig;

        private DiceFaceType _currentFace;

        public DiceFaceType CurrentFace => _currentFace;
        public Rigidbody Rigidbody => _rigidbody;

        public void Awake()
        {
            InitializeDice(_art, _defaultConfig);
            transform.Rotate(Vector3.up, Random.Range(0f, 360f), Space.Self);
            transform.Rotate(Vector3.right, Random.Range(0f, 360f), Space.Self);
            ThrowDice(transform, Random.Range(10,30)).Forget();//Test
        }

        public void InitializeDice(DiceFaceArtHolder holder, DiceConfig config)
        {
            for (int i = 0; i < _faces.Count; i++)
            {
                var faceType = config.FaceConfigs[i].DiceFaceType;
                _faces[i].SetDiceFace(faceType, holder.GetFace(faceType));
                _faces[i].SetWeight(config.FaceConfigs[i].FaceWeight);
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

        public async UniTask ThrowDice(Transform origin, float force)
        {
            transform.position = origin.position;
            _rigidbody.AddForce(origin.forward*force, ForceMode.Impulse);
            await WaitForSettleAndDetectFace();
        }

        public async UniTask ThrowDiceToward(Vector3 targetPosition, float force)
        {
            var direction = (targetPosition - transform.position).normalized;
            _rigidbody.isKinematic = false;
            _rigidbody.AddForce(direction * force, ForceMode.Impulse);
            _rigidbody.AddTorque(
                Random.insideUnitSphere * (force * 0.5f),
                ForceMode.Impulse
            );
            await WaitForSettleAndDetectFace();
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
