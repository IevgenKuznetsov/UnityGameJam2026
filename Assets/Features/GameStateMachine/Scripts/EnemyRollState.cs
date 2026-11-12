using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Gestures;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.GameStateMachine.Scripts
{
    public class EnemyRollState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;

        [Inject]
        public EnemyRollState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
        }

        public async UniTask EnterState()
        {
            _gameUIController.HideAllDiceResults();

            // Player hand rests during enemy turn
            await _matchController.SetPlayerGesture(GestureType.Idle);

            // Wave greeting
            await _matchController.SetEnemyGesture(GestureType.Wave);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Lucky number
            var luckyNumber = Random.Range(
                MatchConstants.LuckyNumberMin,
                MatchConstants.LuckyNumberMax + 1
            );
            _matchController.SetLuckyNumber(luckyNumber);
            await _matchController.RevealLuckyNumber(luckyNumber);

            // Open hand — attract dice
            await _matchController.SetEnemyGesture(GestureType.OpenHand);
            await _matchController.MoveEnemyDiceToHand();

            // Fist — shake dice (plays shuffle sound)
            await _matchController.SetEnemyGesture(GestureType.Fist);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Throw gesture
            _gameUIController.ShowEnemyDiceResults();
            await _matchController.SetEnemyGesture(GestureType.Throw);
            var results = await _matchController.ThrowEnemyDice();
            _matchController.SetEnemyRollResult(results);

            // Reset hand and aura after throw
            await _matchController.SetEnemyGesture(GestureType.Idle);
            await _matchController.ResetEnemyAura();

            await _stateMachine.Enter<PlayerRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
