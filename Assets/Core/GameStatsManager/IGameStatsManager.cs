using Cysharp.Threading.Tasks;

namespace Core.GameStatsManager
{
    public interface IGameStatsManager
    {
        GameStatsData Data { get; }
        string FilePath { get; }
        UniTask Load();
        UniTask Save();
        void SnapshotVolumes(AudioManager.AudioManager audioManager);
        void ApplyVolumes(AudioManager.AudioManager audioManager);
        void ResetMatchStats();
        void ResetForNewGame();
        void RecordMatchResult(bool playerWon);
    }
}
