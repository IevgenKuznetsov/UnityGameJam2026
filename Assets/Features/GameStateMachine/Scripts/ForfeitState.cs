using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameUI;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class ForfeitState : IState
    {
        private const string MainMenuScene = "MainMenu";

        private readonly IStateMachine _stateMachine;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly AudioManager _audioManager;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;

        [Inject]
        public ForfeitState(
            IStateMachine stateMachine,
            IGameStatsManager gameStatsManager,
            AudioManager audioManager,
            GameUIController gameUIController,
            ISceneManagementService sceneManagementService)
        {
            _stateMachine = stateMachine;
            _gameStatsManager = gameStatsManager;
            _audioManager = audioManager;
            _gameUIController = gameUIController;
            _sceneManagementService = sceneManagementService;
        }

        public async UniTask EnterState()
        {
            _gameUIController.ClearForfeitRequest();

            // Monolog and confirmation already handled by GameUIController.
            // Record forfeit as a loss and clear in-progress save
            _gameStatsManager.RecordMatchResult(false);
            _gameStatsManager.Data.CurrentMatch.IsMatchInProgress = false;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();

            // Return to main menu
            await _sceneManagementService.LoadSceneAsync(MainMenuScene);
            await _stateMachine.Enter<MainMenuState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
