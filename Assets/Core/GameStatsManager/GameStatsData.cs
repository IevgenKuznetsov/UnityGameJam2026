using System;
using System.Collections.Generic;

namespace Core.GameStatsManager
{
    [Serializable]
    public class GameStatsData
    {
        public SettingsData Settings = new();
        public LifetimeStatsData LifetimeStats = new();
        public MatchStatsData CurrentMatch = new();
        public RoundSnapshotData CurrentRound = new();
        public Dictionary<string, string> CustomData = new();
    }
}
