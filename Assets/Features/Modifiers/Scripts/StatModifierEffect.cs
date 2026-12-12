using System;
using UnityEngine;

namespace Features.Modifiers
{
    [Serializable]
    public class StatModifierEffect : ModifierEffect
    {
        [SerializeField] private StatTarget _target;
        [SerializeField] private int _delta;

        public StatTarget Target => _target;
        public int Delta => _delta;

        public override void Apply(ModifierRuntimeData data)
        {
            ApplyDelta(data, _delta);
        }

        public override void Revert(ModifierRuntimeData data)
        {
            ApplyDelta(data, -_delta);
        }

        private void ApplyDelta(ModifierRuntimeData data, int delta)
        {
            switch (_target)
            {
                case StatTarget.PlayerHealth:
                    data.PlayerHealthDelta += delta;
                    break;
                case StatTarget.EnemyHealth:
                    data.EnemyHealthDelta += delta;
                    break;
                case StatTarget.PlayerLuck:
                    data.PlayerLuckDelta += delta;
                    break;
                case StatTarget.EnemyLuck:
                    data.EnemyLuckDelta += delta;
                    break;
                case StatTarget.BlessCost:
                    data.BlessCostDelta += delta;
                    break;
                case StatTarget.CurseCost:
                    data.CurseCostDelta += delta;
                    break;
                case StatTarget.RerollCost:
                    data.RerollCostDelta += delta;
                    break;
                case StatTarget.KickCost:
                    data.KickCostDelta += delta;
                    break;
            }
        }
    }
}
