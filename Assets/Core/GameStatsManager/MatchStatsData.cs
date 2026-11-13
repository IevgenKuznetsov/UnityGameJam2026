using System;
using System.Collections.Generic;

namespace Core.GameStatsManager
{
    [Serializable]
    public class MatchStatsData
    {
        public bool IsMatchInProgress;
        public int BlessUsed;
        public int CurseUsed;
        public int RerollUsed;
        public int KickUsed;
        public int RoundsPlayed;
        public int PlayerLuckyRolls;
        public string MatchConfigName = "";
        public List<string> ActiveModifiers = new();
    }
}
