using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MatchMakingState : IState
    {
        private const string GameScene = "GameScene";
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly ISceneManagementService _sceneManagementService;

        [Inject]
        public MatchMakingState(IStateMachine stateMachine, ISceneManagementService sceneManagementService, MatchController controller)
        {
            _stateMachine = stateMachine;
            _matchController = controller;
            _sceneManagementService = sceneManagementService;
        }

        public async UniTask EnterState()
        {
            await _sceneManagementService.LoadSceneAsync(GameScene);
            await _stateMachine.Enter<PlayerRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}