using System;
using Core.GameStatsManager;
using UnityEngine;

namespace Features.Modifiers
{
    [Serializable]
    public class ModifierPrerequisite
    {
        [SerializeField] private PrerequisiteField _field;
        [SerializeField] private ComparisonOp _comparison;
        [SerializeField] private int _threshold;

        public PrerequisiteField Field => _field;
        public ComparisonOp Comparison => _comparison;
        public int Threshold => _threshold;

        public bool IsMet(LifetimeStatsData lifetime, MatchStatsData match, RoundSnapshotData round)
        {
            int value = GetFieldValue(lifetime, match, round);
            return Compare(value, _comparison, _threshold);
        }

        private int GetFieldValue(LifetimeStatsData lifetime, MatchStatsData match, RoundSnapshotData round)
        {
            return _field switch
            {
                PrerequisiteField.TotalMatchWins => lifetime.TotalMatchWins,
                PrerequisiteField.TotalMatchLosses => lifetime.TotalMatchLosses,
                PrerequisiteField.CurrentWinStreak => lifetime.CurrentWinStreak,
                PrerequisiteField.CurrentLoseStreak => lifetime.CurrentLoseStreak,
                PrerequisiteField.BlessUsedTotal => lifetime.BlessUsedTotal,
                PrerequisiteField.CurseUsedTotal => lifetime.CurseUsedTotal,
                PrerequisiteField.RerollUsedTotal => lifetime.RerollUsedTotal,
                PrerequisiteField.KickUsedTotal => lifetime.KickUsedTotal,

                PrerequisiteField.BlessUsed => match?.BlessUsed ?? 0,
                PrerequisiteField.CurseUsed => match?.CurseUsed ?? 0,
                PrerequisiteField.RerollUsed => match?.RerollUsed ?? 0,
                PrerequisiteField.KickUsed => match?.KickUsed ?? 0,
                PrerequisiteField.RoundsPlayed => match?.RoundsPlayed ?? 0,
                PrerequisiteField.PlayerLuckyRolls => match?.PlayerLuckyRolls ?? 0,

                PrerequisiteField.PlayerHealth => round?.PlayerHealth ?? 0,
                PrerequisiteField.EnemyHealth => round?.EnemyHealth ?? 0,
                PrerequisiteField.PlayerLuck => round?.PlayerLuck ?? 0,
                PrerequisiteField.EnemyLuck => round?.EnemyLuck ?? 0,
                PrerequisiteField.RoundNumber => round?.RoundNumber ?? 0,
                PrerequisiteField.PlayerRolledLucky => (round?.PlayerRolledLucky ?? false) ? 1 : 0,
                PrerequisiteField.EnemyRolledLucky => (round?.EnemyRolledLucky ?? false) ? 1 : 0,

                _ => 0
            };
        }

        private static bool Compare(int value, ComparisonOp op, int threshold)
        {
            return op switch
            {
                ComparisonOp.Equal => value == threshold,
                ComparisonOp.NotEqual => value != threshold,
                ComparisonOp.Greater => value > threshold,
                ComparisonOp.Less => value < threshold,
                ComparisonOp.GreaterOrEqual => value >= threshold,
                ComparisonOp.LessOrEqual => value <= threshold,
                _ => false
            };
        }
    }
}
