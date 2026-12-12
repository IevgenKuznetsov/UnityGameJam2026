using Features.GameLogic;

namespace Core.GameStatsManager
{
    public static class GameStatsExtensions
    {
        public static void RecordSkillUsed(this IGameStatsManager stats, DiceSkill skill)
        {
            var match = stats.Data.CurrentMatch;
            var lifetime = stats.Data.LifetimeStats;

            switch (skill)
            {
                case DiceSkill.Bless:
                    match.BlessUsed++;
                    lifetime.BlessUsedTotal++;
                    break;
                case DiceSkill.Curse:
                    match.CurseUsed++;
                    lifetime.CurseUsedTotal++;
                    break;
                case DiceSkill.RerollLeft:
                case DiceSkill.RerollRight:
                    match.RerollUsed++;
                    lifetime.RerollUsedTotal++;
                    break;
                case DiceSkill.KickTable:
                    match.KickUsed++;
                    lifetime.KickUsedTotal++;
                    break;
            }
        }

        public static void SnapshotRound(this IGameStatsManager stats,
            int playerHealth, int playerLuck,
            int enemyHealth, int enemyLuck,
            int luckyNumber, int roundNumber)
        {
            var round = stats.Data.CurrentRound;
            round.PlayerHealth = playerHealth;
            round.PlayerLuck = playerLuck;
            round.EnemyHealth = enemyHealth;
            round.EnemyLuck = enemyLuck;
            round.LuckyNumber = luckyNumber;
            round.RoundNumber = roundNumber;
        }
    }
}
