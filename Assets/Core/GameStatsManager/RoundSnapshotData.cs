using System;

namespace Core.GameStatsManager
{
    [Serializable]
    public class RoundSnapshotData
    {
        public int PlayerHealth;
        public int PlayerLuck;
        public int EnemyHealth;
        public int EnemyLuck;
        public int LuckyNumber;
        public int RoundNumber;
        public bool PlayerRolledLucky;
        public bool EnemyRolledLucky;
    }
}
