using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class ContinueMatchState : IState
    {
        private const string GameScene = "GameScene";
        private const string BattleMusicPrefix = "Music_";

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly AudioManager _audioManager;
        private readonly MonologService _monologService;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly ModifierService _modifierService;

        [Inject]
        public ContinueMatchState(
            IStateMachine stateMachine,
            ISceneManagementService sceneManagementService,
            MatchController matchController,
            GameUIController gameUIController,
            MatchSettingsHolder settingsHolder,
            AudioManager audioManager,
            MonologService monologService,
            IGameStatsManager gameStatsManager,
            ModifierService modifierService)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _settingsHolder = settingsHolder;
            _audioManager = audioManager;
            _monologService = monologService;
            _gameStatsManager = gameStatsManager;
            _modifierService = modifierService;
        }

        public async UniTask EnterState()
        {
            var matchData = _gameStatsManager.Data.CurrentMatch;
            var roundData = _gameStatsManager.Data.CurrentRound;

            var matchSettings = _settingsHolder.SelectByName(matchData.MatchConfigName);

            await _sceneManagementService.LoadSceneAsync(GameScene);

            _matchController.SetMatchSettings(matchSettings);
            _matchController.StartNewMatch();
            _matchController.RestoreMatchState(
                roundData.PlayerHealth,
                roundData.PlayerLuck,
                roundData.EnemyHealth,
                roundData.EnemyLuck,
                roundData.LuckyNumber);

            _gameUIController.InitializeStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck);

            // Restore active modifiers
            _modifierService.Reset();
            foreach (var modId in matchData.ActiveModifiers)
            {
                var config = matchSettings.FindModifierById(modId);
                if (config == null) continue;

                _modifierService.ActivateModifier(config);
                _gameUIController.AddModifierIcon(config);
            }

            _matchController.SetModifierData(_modifierService.RuntimeData);
            _matchController.ApplyModifierStatDeltas();

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck);

            var musicIndex = UnityEngine.Random.Range(1, 6);
            _audioManager.PlayMusic($"{BattleMusicPrefix}{musicIndex}");

            await _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
