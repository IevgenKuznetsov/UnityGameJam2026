using Core.GameStatsManager;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.GameLogic
{
    [CreateAssetMenu(menuName = "Data/MatchSettingsHolder", fileName = "MatchSettingsHolder")]
    public class MatchSettingsHolder : ScriptableObject
    {
        [Title("Difficulty Settings")]
        [SerializeField] private MatchSettings _tutorial;
        [SerializeField] private MatchSettings _easy;
        [SerializeField] private MatchSettings _medium;
        [SerializeField] private MatchSettings _hard;
        [SerializeField] private MatchSettings _random;

        public MatchSettings Tutorial => _tutorial;
        public MatchSettings Easy => _easy;
        public MatchSettings Medium => _medium;
        public MatchSettings Hard => _hard;

        public MatchSettings Current { get; private set; }

        public MatchSettings SelectForMatch(LifetimeStatsData lifetime)
        {
            int wins = lifetime.TotalMatchWins;

            Current = wins switch
            {
                0 => _tutorial,
                < 3 => _easy,
                < 6 => _medium,
                < 7 => _hard,
                _ => _random
            };

            return Current;
        }

        public MatchSettings SelectByName(string configName)
        {
            MatchSettings[] all = { _tutorial, _easy, _medium, _hard, _random };
            foreach (var settings in all)
            {
                if (settings != null && settings.name == configName)
                {
                    Current = settings;
                    return Current;
                }
            }

            // Fallback: use easy if name not found
            Current = _easy;
            return Current;
        }
    }
}
