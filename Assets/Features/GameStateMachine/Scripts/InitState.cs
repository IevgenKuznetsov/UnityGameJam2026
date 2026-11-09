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

        [Inject]
        public InitState(IStateMachine stateMachine, ISceneManagementService sceneManagementService)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
        }
        public async UniTask EnterState()
        {
            await LoadPlayerProgress();
            await _sceneManagementService.LoadSceneAsync(MainMenuScene);
            _stateMachine.Enter<MainMenuState>().Forget();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
        
        private UniTask LoadPlayerProgress()
        {
            
            return UniTask.CompletedTask;
        }

        
    }
}