using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.MonologSystem;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MatchMakingState : IState
    {
        private const string GameScene = "GameScene";
        private const string DialogMusic = "Dialog";
        private const string BattleMusicPrefix = "Music_";

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;
        private readonly MatchSettings _matchSettings;
        private readonly AudioManager _audioManager;
        private readonly MonologService _monologService;
        private readonly IGameStatsManager _gameStatsManager;

        [Inject]
        public MatchMakingState(
            IStateMachine stateMachine,
            ISceneManagementService sceneManagementService,
            MatchController matchController,
            GameUIController gameUIController,
            MatchSettings testSettings,
            AudioManager audioManager,
            MonologService monologService,
            IGameStatsManager gameStatsManager)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _matchSettings = testSettings;
            _audioManager = audioManager;
            _monologService = monologService;
            _gameStatsManager = gameStatsManager;
        }

        public async UniTask EnterState()
        {
            await _sceneManagementService.LoadSceneAsync(GameScene);
            _audioManager.PlayMusic(DialogMusic);

            // GameplayScope in the loaded scene handles:
            // - Binding GameSceneReferences to MatchController
            // - Binding GameUIView to GameUIController
            // - Swapping the state machine resolver to the child scope

            _matchController.SetMatchSettings(_matchSettings);
            _matchController.StartNewMatch();

            _gameStatsManager.ResetMatchStats();
            _gameStatsManager.Data.CurrentMatch.MatchConfigName = _matchSettings.name;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();

            _gameUIController.InitializeStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            

            var musicIndex = UnityEngine.Random.Range(1, 6);
            _audioManager.PlayMusic($"{BattleMusicPrefix}{musicIndex}");
            await _monologService.ShowMonolog(MonologuePlace.Greeting, _matchSettings);
            await _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
