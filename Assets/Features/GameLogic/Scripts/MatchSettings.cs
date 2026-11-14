using System.Collections.Generic;
using Features.Dices;
using Features.Modifiers;
using Features.MonologSystem;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace Features.GameLogic
{
    [CreateAssetMenu(menuName = "Data/MatchSettings", fileName = "MatchSettings")]
    public class MatchSettings : SerializedScriptableObject
    {
        [SerializeField] private int _maxHealth;
        [SerializeField] private int _maxLuck;
        [SerializeField] private int _defaultHealth;
        [SerializeField] private int _defaultLuck;
        [SerializeField] private DiceConfig _diceConfig;
        [SerializeField] private Color _lightColor;

        [Title("Dice Sets")]
        [SerializeField] private DiceConfig _dangerousDiceConfig;
        [SerializeField] private DiceConfig _luckyDiceConfig;
        [SerializeField] private DiceConfig _healDiceConfig;

        [Title("Skill Costs (Luck)")]
        [SerializeField] private int _blessCost = 1;
        [SerializeField] private int _curseCost = 1;
        [SerializeField] private int _rerollCost = 2;
        [SerializeField] private int _kickTableCost = 3;

        [Title("Throw Settings")]
        [SerializeField] private float _throwForceMin = 20f;
        [SerializeField] private float _throwForceMax = 35f;
        [SerializeField] private float _throwTorque = 12f;
        [SerializeField] private float _diceSeparation = 0.6f;

        [Title("Kick Table Physics")]
        [SerializeField] private float _kickVerticalForce = 8f;
        [SerializeField] private float _kickTorque = 4f;

        public int MaxHealth => _maxHealth;
        public int MaxLuck => _maxLuck;
        public int DefaultHealth => _defaultHealth;
        public int DefaultLuck => _defaultLuck;
        public DiceConfig DiceConfig => _diceConfig;
        public Color LightColor => _lightColor;

        public DiceConfig GetDiceConfig(DiceSetType diceSet)
        {
            return diceSet switch
            {
                DiceSetType.Dangerous => _dangerousDiceConfig != null ? _dangerousDiceConfig : _diceConfig,
                DiceSetType.Lucky => _luckyDiceConfig != null ? _luckyDiceConfig : _diceConfig,
                DiceSetType.Heal => _healDiceConfig != null ? _healDiceConfig : _diceConfig,
                _ => _diceConfig
            };
        }

        public int BlessCost => _blessCost;
        public int CurseCost => _curseCost;
        public int RerollCost => _rerollCost;
        public int KickTableCost => _kickTableCost;

        public float ThrowForceMin => _throwForceMin;
        public float ThrowForceMax => _throwForceMax;
        public float ThrowTorque => _throwTorque;
        public float DiceSeparation => _diceSeparation;

        public float KickVerticalForce => _kickVerticalForce;
        public float KickTorque => _kickTorque;

        [Title("Modifiers")]
        [SerializeField] private List<ModifierConfig> _persistentModifiers = new();
        [SerializeField] private List<ModifierConfig> _randomModifierPool = new();
        [SerializeField] private int _randomModifierCount = 1;
        [SerializeField] private List<ModifierConfig> _dynamicModifierPool = new();

        public List<ModifierConfig> PersistentModifiers => _persistentModifiers;
        public List<ModifierConfig> RandomModifierPool => _randomModifierPool;
        public int RandomModifierCount => _randomModifierCount;
        public List<ModifierConfig> DynamicModifierPool => _dynamicModifierPool;

        [Title("Monologues")]
        [OdinSerialize]
        private Dictionary<MonologuePlace, MonologIdList> _monologueMap = new();

        public List<string> GetMonologIds(MonologuePlace place)
        {
            if (_monologueMap.TryGetValue(place, out var list))
                return list.Ids;

            return null;
        }

        public ModifierConfig FindModifierById(string id)
        {
            foreach (var mod in _persistentModifiers)
                if (mod != null && mod.Id == id) return mod;
            foreach (var mod in _randomModifierPool)
                if (mod != null && mod.Id == id) return mod;
            foreach (var mod in _dynamicModifierPool)
                if (mod != null && mod.Id == id) return mod;
            return null;
        }
    }
}