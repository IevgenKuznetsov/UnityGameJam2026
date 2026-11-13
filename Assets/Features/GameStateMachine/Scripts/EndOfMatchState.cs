using System;
using Core.AudioManager;
using Core.GameStatsManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using UnityEngine;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class EndOfMatchState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly AudioManager _audioManager;

        public event Action<bool> OnMatchEnded;

        [Inject]
        public EndOfMatchState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            IGameStatsManager gameStatsManager,
            AudioManager audioManager)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _gameStatsManager = gameStatsManager;
            _audioManager = audioManager;
        }

        public async UniTask EnterState()
        {
            var playerWon = _matchController.PlayerWon;
            OnMatchEnded?.Invoke(playerWon);

            _gameStatsManager.RecordMatchResult(playerWon);
            _gameStatsManager.Data.CurrentMatch.IsMatchInProgress = false;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();

            Debug.Log(playerWon ? "Player wins the match!" : "Enemy wins the match!");

            // Placeholder — show result, wait for input
            // On "Play Again": matchController.StartNewMatch() → Enter<MatchMakingState>()
            // On "Main Menu":  matchController.Unbind() → Enter<MainMenuState>()
        }

        public UniTask ExitState()
        {
            // Unbind is handled by GameplayScope.OnDestroy when the scene unloads
            return UniTask.CompletedTask;
        }
    }
}
