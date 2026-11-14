using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class InitState : IState
    {
        private const string MainMenuScene = "MainMenu";

        private readonly ISceneManagementService _sceneManagementService;
        private readonly IStateMachine _stateMachine;
        private readonly AudioManager _audioManager;
        private readonly IGameStatsManager _gameStatsManager;

        [Inject]
        public InitState(
            IStateMachine stateMachine,
            ISceneManagementService sceneManagementService,
            AudioManager audioManager,
            IGameStatsManager gameStatsManager)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _audioManager = audioManager;
            _gameStatsManager = gameStatsManager;
        }

        public async UniTask EnterState()
        {
            await LoadPlayerProgress();
            await _sceneManagementService.LoadSceneAsync(MainMenuScene);
            await UniTask.WaitUntil(() => _audioManager.IsInitialized);
            _gameStatsManager.ApplyVolumes(_audioManager);
            _stateMachine.Enter<MainMenuState>().Forget();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }

        private async UniTask LoadPlayerProgress()
        {
            await _gameStatsManager.Load();
        }
    }
}