using System;

namespace Core.GameStatsManager
{
    [Serializable]
    public class LifetimeStatsData
    {
        public int TotalMatchWins;
        public int TotalMatchLosses;
        public int CurrentWinStreak;
        public int CurrentLoseStreak;
        public int BlessUsedTotal;
        public int CurseUsedTotal;
        public int RerollUsedTotal;
        public int KickUsedTotal;
    }
}
