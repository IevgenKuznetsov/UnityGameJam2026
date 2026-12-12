using System;
using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Popups.ConfirmPopup;
using UnityEngine;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class EndOfMatchState : IState
    {
        private const string MainMenuScene = "MainMenu";

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly AudioManager _audioManager;
        private readonly ConfirmPopupController _confirmPopupController;
        private readonly ISceneManagementService _sceneManagementService;
        private readonly MatchSettingsHolder _settingsHolder;

        public event Action<bool> OnMatchEnded;

        [Inject]
        public EndOfMatchState(
            IStateMachine stateMachine,
            MatchController matchController,
            IGameStatsManager gameStatsManager,
            AudioManager audioManager,
            ConfirmPopupController confirmPopupController,
            ISceneManagementService sceneManagementService,
            MatchSettingsHolder settingsHolder)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameStatsManager = gameStatsManager;
            _audioManager = audioManager;
            _confirmPopupController = confirmPopupController;
            _sceneManagementService = sceneManagementService;
            _settingsHolder = settingsHolder;
        }

        public async UniTask EnterState()
        {
            var playerWon = _matchController.PlayerWon;
            var isDraw = _matchController.PlayerHealth <= 0 && _matchController.EnemyHealth <= 0;
            _audioManager.StopMusic();
            _audioManager.PlaySound(isDraw ? "Failure" : playerWon ? "Victory" : "Failure");
            OnMatchEnded?.Invoke(playerWon);

            _gameStatsManager.RecordMatchResult(playerWon);
            _gameStatsManager.Data.CurrentMatch.IsMatchInProgress = false;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();
            
            Debug.Log(playerWon ? "Player wins the match!" : "Enemy wins the match!");

            var message = playerWon && _settingsHolder.Current == _settingsHolder.Hard
                ? "Congratulations! You've beat mysterious stranger! Another round?"
                : "Another round?";
            var confirmed = await _confirmPopupController.Show(message);

            if (confirmed)
            {
                await _stateMachine.Enter<MatchMakingState>();
            }
            else
            {
                await _sceneManagementService.LoadSceneAsync(MainMenuScene);
                await _stateMachine.Enter<MainMenuState>();
            }
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
