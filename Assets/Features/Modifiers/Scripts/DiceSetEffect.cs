using System;
using UnityEngine;

namespace Features.Modifiers
{
    [Serializable]
    public class DiceSetEffect : ModifierEffect
    {
        [SerializeField] private DiceSetType _diceSet;

        public DiceSetType DiceSet => _diceSet;

        public override void Apply(ModifierRuntimeData data)
        {
            data.DiceSetOverride = _diceSet;
        }

        public override void Revert(ModifierRuntimeData data)
        {
            data.DiceSetOverride = DiceSetType.Normal;
        }
    }
}
