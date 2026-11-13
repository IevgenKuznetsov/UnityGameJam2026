using System.Collections.Generic;

namespace Features.Modifiers
{
    public class ModifierRuntimeData
    {
        public int PlayerHealthDelta;
        public int EnemyHealthDelta;
        public int PlayerLuckDelta;
        public int EnemyLuckDelta;
        public int BlessCostDelta;
        public int CurseCostDelta;
        public int RerollCostDelta;
        public int KickCostDelta;
        public DiceSetType DiceSetOverride;
        public bool HasDiceSetOverride => DiceSetOverride != DiceSetType.Normal;

        public List<RoundBonus> RoundBonuses { get; } = new();
    }
}
