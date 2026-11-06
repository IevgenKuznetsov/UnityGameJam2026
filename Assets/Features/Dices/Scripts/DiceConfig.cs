using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.Dices
{
    [CreateAssetMenu(fileName = "DiceConfig", menuName = "Data/DiceConfig")]
    public class DiceConfig : ScriptableObject
    {
        [SerializeField] private string _diceName;
        [LabelText("Faces go Top, Left, Bach, Right, Front, Bottom")]
        [SerializeField] private List<DiceFaceConfig> _faceConfigs;
        [SerializeField] private Vector2 _weightRange = new Vector2(1f, 5f);
        
        public string DiceName => _diceName;
        public List<DiceFaceConfig> FaceConfigs => _faceConfigs;
        public Vector2 WeightRange => _weightRange;

        #if UNITY_EDITOR
        [SerializeField] private float _startWeight = -0.25f;
        [SerializeField] private float _stepWeightChange = 0.1f;
        
        [Button]
        private void GenerateFaceConfigs()
        {
            _faceConfigs = new List<DiceFaceConfig>();
            var currentWeight = _startWeight;
            for (int i = 0; i < 6; ++i)
            {
                DiceFaceType faceType = (DiceFaceType)(i+1);
                _faceConfigs.Add(new DiceFaceConfig(faceType, currentWeight));
                currentWeight += _stepWeightChange;
            }
        }
        
        #endif
        
        [Serializable]
        public class DiceFaceConfig
        {
            [SerializeField] private DiceFaceType _diceFaceType;
            [SerializeField] private float _faceWeight = 1f;
            [SerializeField] private float _luckChangeOfWeight = 0f;
        
            public DiceFaceType DiceFaceType => _diceFaceType;
            public float FaceWeight => _faceWeight;
            public float LuckChangeOfWeight => _luckChangeOfWeight;

            public DiceFaceConfig()
            {
            }

            public DiceFaceConfig(DiceFaceType diceFaceType, float luckChangeOfWeight)
            {
                _diceFaceType = diceFaceType;
                _luckChangeOfWeight = luckChangeOfWeight;
            }
        }
    }
    
}