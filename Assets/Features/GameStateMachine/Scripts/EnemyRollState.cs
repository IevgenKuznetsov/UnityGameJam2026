using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.Gestures;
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
            // Wave greeting
            await _matchController.SetEnemyGesture(EnemyGestureType.Wave);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Lucky number
            var luckyNumber = Random.Range(
                MatchConstants.LuckyNumberMin,
                MatchConstants.LuckyNumberMax + 1
            );
            _matchController.SetLuckyNumber(luckyNumber);
            await _matchController.RevealLuckyNumber(luckyNumber);

            // Open hand — attract dice
            await _matchController.SetEnemyGesture(EnemyGestureType.OpenHand);
            await _matchController.MoveEnemyDiceToHand();

            // Fist — shake dice (plays shuffle sound)
            await _matchController.SetEnemyGesture(EnemyGestureType.Fist);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Throw gesture
            await _matchController.SetEnemyGesture(EnemyGestureType.Throw);
            var results = await _matchController.ThrowEnemyDice();
            _matchController.SetEnemyRollResult(results);

            // Reset hand and aura after throw
            await _matchController.SetEnemyGesture(EnemyGestureType.Idle);
            await _matchController.ResetEnemyAura();

            await _stateMachine.Enter<PlayerRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
