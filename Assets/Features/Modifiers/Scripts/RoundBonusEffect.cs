using System;
using UnityEngine;

namespace Features.Modifiers
{
    [Serializable]
    public class RoundBonusEffect : ModifierEffect
    {
        [SerializeField] private RoundBonusTrigger _trigger;
        [SerializeField] private RoundBonusStat _stat;
        [SerializeField] private int _delta;

        public RoundBonusTrigger Trigger => _trigger;
        public RoundBonusStat Stat => _stat;
        public int Delta => _delta;

        public override void Apply(ModifierRuntimeData data)
        {
            data.RoundBonuses.Add(new RoundBonus(_trigger, _stat, _delta));
        }

        public override void Revert(ModifierRuntimeData data)
        {
            for (int i = data.RoundBonuses.Count - 1; i >= 0; i--)
            {
                var b = data.RoundBonuses[i];
                if (b.Trigger == _trigger && b.Stat == _stat && b.Delta == _delta)
                {
                    data.RoundBonuses.RemoveAt(i);
                    return;
                }
            }
        }
    }
}
