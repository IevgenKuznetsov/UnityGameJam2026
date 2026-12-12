using System;
using UnityEngine;

namespace Features.Modifiers
{
    [Serializable]
    public class ReduceMaxHealthEffect : ModifierEffect
    {
        [SerializeField] private bool _targetPlayer = true;
        [SerializeField] private int _amount = 1;

        public override void Apply(ModifierRuntimeData data)
        {
            if (_targetPlayer)
                data.PlayerHealthDelta -= _amount;
            else
                data.EnemyHealthDelta -= _amount;
        }

        public override void Revert(ModifierRuntimeData data)
        {
            if (_targetPlayer)
                data.PlayerHealthDelta += _amount;
            else
                data.EnemyHealthDelta += _amount;
        }
    }
}
