using Features.Dices;
using UnityEngine;

namespace Features.GameLogic
{
    [CreateAssetMenu(menuName = "Data/MatchSettings", fileName = "MatchSettings")]
    public class MatchSettings : ScriptableObject
    {
        [SerializeField] private int _maxHealth;
        [SerializeField] private int _maxLuck;
        [SerializeField] private int _defaultHealth;
        [SerializeField] private int _defaultLuck;
        [SerializeField] private DiceConfig _diceConfig;
        [SerializeField] private DiceConfig.DiceFaceConfig _diceFaceConfig;
        
        public int MaxHealth => _maxHealth;
        public int MaxLuck => _maxLuck;
        public int DefaultHealth => _defaultHealth;
        public int DefaultLuck => _defaultLuck;
        public DiceConfig DiceConfig => _diceConfig;
        public DiceConfig.DiceFaceConfig DiceFaceConfig => _diceFaceConfig;
        
    }
}