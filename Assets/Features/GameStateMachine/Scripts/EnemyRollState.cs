using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.GameStateMachine.Scripts
{
    public class EnemyRollState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;

        [Inject]
        public EnemyRollState(IStateMachine stateMachine, MatchController matchController)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
        }

        public async UniTask EnterState()
        {
            await _matchController.MoveEnemyDiceToHand();

            var luckyNumber = Random.Range(
                MatchConstants.LuckyNumberMin,
                MatchConstants.LuckyNumberMax + 1
            );
            _matchController.SetLuckyNumber(luckyNumber);
            await _matchController.RevealLuckyNumber(luckyNumber);

            // Enemy "considers buff" — placeholder
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            var results = await _matchController.ThrowEnemyDice();
            _matchController.SetEnemyRollResult(results);

            await _stateMachine.Enter<PlayerRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
