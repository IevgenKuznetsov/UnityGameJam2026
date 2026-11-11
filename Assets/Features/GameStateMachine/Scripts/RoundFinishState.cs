using System;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class RoundFinishState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;

        public event Action<RoundOutcome> OnRoundFinished;

        [Inject]
        public RoundFinishState(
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
            var playerSum = _matchController.GetPlayerRollSum();
            var enemySum = _matchController.GetEnemyRollSum();
            var luckyNum = _matchController.LuckyNumber;

            var playerDist = Math.Abs(playerSum - luckyNum);
            var enemyDist = Math.Abs(enemySum - luckyNum);

            var outcome = BuildOutcome(playerSum, enemySum, luckyNum, playerDist, enemyDist);

            _matchController.ApplyRoundOutcome(outcome);
            OnRoundFinished?.Invoke(outcome);

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            _matchController.ResetRoundState();
            await UniTask.WhenAll(
                _matchController.HideLuckyNumber(),
                _matchController.ResetAllDiceAura());

            if (_matchController.IsMatchOver)
                await _stateMachine.Enter<EndOfMatchState>();
            else
                await _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }

        private static RoundOutcome BuildOutcome(
            int playerSum, int enemySum, int luckyNum,
            int playerDist, int enemyDist)
        {
            var outcome = new RoundOutcome
            {
                PlayerSum = playerSum,
                EnemySum = enemySum,
                LuckyNumber = luckyNum
            };

            if (playerDist < enemyDist)
            {
                outcome.Type = OutcomeType.PlayerWin;
                outcome.PlayerLuckDelta = MatchConstants.WinLuckCost;
                outcome.EnemyLuckDelta = MatchConstants.LoseLuckGain;
                outcome.EnemyHpDelta = MatchConstants.LoseHpCost;
            }
            else if (enemyDist < playerDist)
            {
                outcome.Type = OutcomeType.EnemyWin;
                outcome.EnemyLuckDelta = MatchConstants.WinLuckCost;
                outcome.PlayerLuckDelta = MatchConstants.LoseLuckGain;
                outcome.PlayerHpDelta = MatchConstants.LoseHpCost;
            }
            else if (playerSum == luckyNum && enemySum == luckyNum)
            {
                outcome.Type = OutcomeType.LuckyTie;
                outcome.PlayerLuckDelta = MatchConstants.LuckyTieLuckGain;
                outcome.EnemyLuckDelta = MatchConstants.LuckyTieLuckGain;
            }
            else
            {
                outcome.Type = OutcomeType.NormalTie;
                outcome.PlayerHpDelta = MatchConstants.NormalTieHpCost;
                outcome.EnemyHpDelta = MatchConstants.NormalTieHpCost;
                outcome.PlayerLuckDelta = MatchConstants.NormalTieLuckGain;
                outcome.EnemyLuckDelta = MatchConstants.NormalTieLuckGain;
            }

            return outcome;
        }
    }
}
