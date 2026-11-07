using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MatchMakingState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;

        [Inject]
        public MatchMakingState(IStateMachine stateMachine, MatchController controller)
        {
            _stateMachine = stateMachine;
            _matchController = controller;
        }

        public async UniTask EnterState()
        {
            await _stateMachine.Enter<PlayerTurnState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}