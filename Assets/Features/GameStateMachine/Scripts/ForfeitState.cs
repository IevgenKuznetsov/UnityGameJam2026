using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.MonologSystem;
using Features.Popups.ConfirmPopup;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class ForfeitState : IState
    {
        private const string MainMenuScene = "MainMenu";

        private readonly IStateMachine _stateMachine;
        private readonly ConfirmPopupController _confirmPopupController;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly AudioManager _audioManager;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;

        [Inject]
        public ForfeitState(
            IStateMachine stateMachine,
            ConfirmPopupController confirmPopupController,
            MonologService monologService,
            MatchSettingsHolder settingsHolder,
            IGameStatsManager gameStatsManager,
            AudioManager audioManager,
            GameUIController gameUIController,
            ISceneManagementService sceneManagementService)
        {
            _stateMachine = stateMachine;
            _confirmPopupController = confirmPopupController;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
            _gameStatsManager = gameStatsManager;
            _audioManager = audioManager;
            _gameUIController = gameUIController;
            _sceneManagementService = sceneManagementService;
        }

        public async UniTask EnterState()
        {
            _gameUIController.ClearForfeitRequest();

            var confirmed = await _confirmPopupController.Show("Forfeit game?");

            if (!confirmed)
            {
                await ReturnToPreviousState();
                return;
            }

            // Play Exit monologue
            var matchSettings = _settingsHolder.Current;
            if (matchSettings != null)
                await _monologService.ShowMonolog(MonologuePlace.Exit, matchSettings);

            // Clear in-progress save
            _gameStatsManager.Data.CurrentMatch.IsMatchInProgress = false;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();

            // Return to main menu
            await _sceneManagementService.LoadSceneAsync(MainMenuScene);
            await _stateMachine.Enter<MainMenuState>();
        }

        private async UniTask ReturnToPreviousState()
        {
            var returnState = _gameUIController.ForfeitReturnState;
            _gameUIController.ForfeitReturnState = null;

            if (returnState == typeof(PlayerRollState))
                await _stateMachine.Enter<PlayerRollState>();
            else if (returnState == typeof(PlayerSkillsState))
                await _stateMachine.Enter<PlayerSkillsState>();
            else
                await _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
