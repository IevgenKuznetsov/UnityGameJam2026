using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class EnemySkillsState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;

        [Inject]
        public EnemySkillsState(IStateMachine stateMachine, MatchController matchController)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
        }

        public async UniTask EnterState()
        {
            // Enemy acts first so the player can see the enemy's choice and react
            await _matchController.ShowEnemyComment();

            // Enemy skill decision — placeholder delay
            await UniTask.Delay(MatchConstants.EnemySkillDelayMs);

            await _stateMachine.Enter<PlayerSkillsState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
