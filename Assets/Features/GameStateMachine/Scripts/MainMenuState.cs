using Core.PopupManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Popups.MainMenuPopup;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MainMenuState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly ISceneManagementService _sceneManagementService;
        private readonly IPopupManager _popupManager;

        [Inject]
        public MainMenuState(IStateMachine stateMachine, ISceneManagementService sceneManagementService, IPopupManager popupManager)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _popupManager = popupManager;
        }
        
        public async UniTask EnterState()
        {
            await _popupManager.ShowPopup<MainMenuView>(PopupType.MainMenu);
        }
        
        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}