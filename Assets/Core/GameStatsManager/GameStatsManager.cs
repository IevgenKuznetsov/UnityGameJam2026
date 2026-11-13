using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Core.GameStatsManager
{
    public sealed class GameStatsManager : IGameStatsManager
    {
        private const string FileName = "game_stats.json";
        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };

        private GameStatsData _data = new();

        public GameStatsData Data => _data;
        public string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public UniTask Load()
        {
            var path = FilePath;
            if (!File.Exists(path))
            {
                _data = new GameStatsData();
                Debug.Log($"[GameStatsManager] No save file found, using defaults. Path: {path}");
                return UniTask.CompletedTask;
            }

            var json = File.ReadAllText(path);
            _data = JsonConvert.DeserializeObject<GameStatsData>(json, JsonSettings) ?? new GameStatsData();
            Debug.Log($"[GameStatsManager] Loaded stats from {path}");
            return UniTask.CompletedTask;
        }

        public UniTask Save()
        {
            var json = JsonConvert.SerializeObject(_data, JsonSettings);
            File.WriteAllText(FilePath, json);
            return UniTask.CompletedTask;
        }

        public void SnapshotVolumes(AudioManager.AudioManager audioManager)
        {
            _data.Settings.MasterVolume = audioManager.GetMasterVolume();
            _data.Settings.MusicVolume = audioManager.GetVolume(AudioManager.AudioType.Music);
            _data.Settings.SfxVolume = audioManager.GetVolume(AudioManager.AudioType.Sfx);
            _data.Settings.VoiceVolume = audioManager.GetVolume(AudioManager.AudioType.Voice);
        }

        public void ApplyVolumes(AudioManager.AudioManager audioManager)
        {
            audioManager.ChangeMasterVolume(_data.Settings.MasterVolume);
            audioManager.ChangeVolume(_data.Settings.MusicVolume, AudioManager.AudioType.Music);
            audioManager.ChangeVolume(_data.Settings.SfxVolume, AudioManager.AudioType.Sfx);
            audioManager.ChangeVolume(_data.Settings.VoiceVolume, AudioManager.AudioType.Voice);
        }

        public void ResetMatchStats()
        {
            _data.CurrentMatch = new MatchStatsData();
            _data.CurrentRound = new RoundSnapshotData();
        }

        public void ResetForNewGame()
        {
            var preservedSettings = _data.Settings;
            var preservedLifetime = _data.LifetimeStats;
            _data = new GameStatsData { Settings = preservedSettings, LifetimeStats = preservedLifetime };
        }

        public void RecordMatchResult(bool playerWon)
        {
            var lifetime = _data.LifetimeStats;

            if (playerWon)
            {
                lifetime.TotalMatchWins++;
                lifetime.CurrentWinStreak++;
                lifetime.CurrentLoseStreak = 0;
            }
            else
            {
                lifetime.TotalMatchLosses++;
                lifetime.CurrentLoseStreak++;
                lifetime.CurrentWinStreak = 0;
            }
        }
    }
}
