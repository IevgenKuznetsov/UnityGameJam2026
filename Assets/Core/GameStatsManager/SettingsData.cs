using System;

namespace Core.GameStatsManager
{
    [Serializable]
    public class SettingsData
    {
        public string Locale = "EN";
        public float MasterVolume = 1f;
        public float MusicVolume = 1f;
        public float SfxVolume = 1f;
        public float VoiceVolume = 1f;
    }
}
