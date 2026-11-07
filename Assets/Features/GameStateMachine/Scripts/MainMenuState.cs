using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Popups.MainMenuPopup;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MainMenuState : IState
    {
        private readonly MainMenuController _mainMenuController;
        private readonly IStateMachine _stateMachine;

        [Inject]
        public MainMenuState(IStateMachine stateMachine, MainMenuController mainMenuController)
        {
            _mainMenuController = mainMenuController;
            _stateMachine = stateMachine;
        }

        public async UniTask EnterState()
        {
            await _mainMenuController.Show();
            _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            _mainMenuController.Hide();
            return UniTask.CompletedTask;
        }
    }
}