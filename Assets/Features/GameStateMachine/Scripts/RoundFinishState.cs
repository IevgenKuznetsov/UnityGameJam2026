using System;
using Core.AudioManager;
using Core.GameStatsManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using static Features.MonologSystem.MonologuePlace;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class RoundFinishState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly ModifierService _modifierService;
        private readonly AudioManager _audioManager;

        public event Action<RoundOutcome> OnRoundFinished;

        [Inject]
        public RoundFinishState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            AudioManager audioManager,
            MonologService monologService,
            MatchSettingsHolder settingsHolder,
            IGameStatsManager gameStatsManager,
            ModifierService modifierService)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
            _gameStatsManager = gameStatsManager;
            _modifierService = modifierService;
            _audioManager = audioManager;
        }

        public async UniTask EnterState()
        {
            _gameUIController.HideCloseButton();
            var playerSum = _matchController.GetPlayerRollSum();
            var enemySum = _matchController.GetEnemyRollSum();
            var luckyNum = _matchController.LuckyNumber;

            var playerDist = Math.Abs(playerSum - luckyNum);
            var enemyDist = Math.Abs(enemySum - luckyNum);

            var outcome = BuildOutcome(playerSum, enemySum, luckyNum, playerDist, enemyDist);

            if (playerSum == luckyNum)
                _gameStatsManager.Data.CurrentMatch.PlayerLuckyRolls++;

            _matchController.ApplyRoundBonuses(outcome);
            PlayRoundOutcomeSound(outcome.Type);
            _gameUIController.ShowRoundOutcome(outcome.Type);
            _matchController.ApplyRoundOutcome(outcome);
            OnRoundFinished?.Invoke(outcome);

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            _gameStatsManager.SnapshotRound(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck,
                luckyNum,
                _gameStatsManager.Data.CurrentMatch.RoundsPlayed);
            _gameStatsManager.Data.CurrentRound.PlayerRolledLucky = playerSum == luckyNum;
            _gameStatsManager.Data.CurrentRound.EnemyRolledLucky = enemySum == luckyNum;

            await UniTask.Delay(MatchConstants.RoundOutcomeDelayMs);

            if (outcome.Type == OutcomeType.PlayerWin || outcome.Type == OutcomeType.EnemyWin)
            {
                var roundPlace = outcome.Type == OutcomeType.PlayerWin
                    ? PlayerWinRound
                    : PlayerLoseRound;
                await _monologService.ShowMonolog(roundPlace, _settingsHolder.Current, chance: 40);
            }

            // Luck boundary checks — reset to 4 and show monolog (round outcome may change luck)
            await LuckBoundaryHelper.CheckBothPlayers(
                _matchController, _gameUIController, _monologService, _settingsHolder.Current,
                _modifierService, _settingsHolder.Current.DynamicModifierPool);

            if (_matchController.IsMatchOver)
            {
                var matchPlace = _matchController.PlayerWon ? PlayerWinMatch : PlayerLoseMatch;
                await _monologService.ShowMonolog(matchPlace, _settingsHolder.Current);
            }

            _gameUIController.HideAllDiceResults();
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

        private void PlayRoundOutcomeSound(OutcomeType type)
        {
            var sfx = type switch
            {
                OutcomeType.PlayerWin => "RoundWin",
                OutcomeType.EnemyWin => "RoundLose",
                _ => "RoundDraw"
            };
            _audioManager.PlaySound(sfx);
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
