using System;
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

        public event Action<bool> OnMatchEnded;

        [Inject]
        public EndOfMatchState(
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
            var playerWon = _matchController.PlayerWon;
            OnMatchEnded?.Invoke(playerWon);

            Debug.Log(playerWon ? "Player wins the match!" : "Enemy wins the match!");

            // Placeholder — show result, wait for input
            // On "Play Again": matchController.StartNewMatch() → Enter<MatchMakingState>()
            // On "Main Menu":  matchController.Unbind() → Enter<MainMenuState>()

            await UniTask.CompletedTask;
        }

        public UniTask ExitState()
        {
            // Unbind is handled by GameplayScope.OnDestroy when the scene unloads
            return UniTask.CompletedTask;
        }
    }
}
