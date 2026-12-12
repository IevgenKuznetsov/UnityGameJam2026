using Core.AudioManager;
using Core.GameStatsManager;
using Core.PopupManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameStateMachine.Scripts;
using Features.Popups.ConfirmPopup;
using Features.Popups.SettingsMenuPopup;
using UnityEngine;
using VContainer;

namespace Features.Popups.MainMenuPopup
{
    public class MainMenuController : BasePopupController<MainMenuView>
    {
        private readonly IPopupManager _popupManager;
        private readonly IStateMachine _stateMachine;
        private readonly AudioManager _audioManager;
        private readonly SettingsMenuController _settingsMenuController;
        private readonly ConfirmPopupController _confirmPopupController;
        private readonly IGameStatsManager _gameStatsManager;

        [Inject]
        public MainMenuController(
            IPopupManager popupManager,
            IStateMachine stateMachine,
            AudioManager audioManager,
            SettingsMenuController settingsMenuController,
            ConfirmPopupController confirmPopupController,
            IGameStatsManager gameStatsManager)
        {
            _popupManager = popupManager;
            _stateMachine = stateMachine;
            _audioManager = audioManager;
            _settingsMenuController = settingsMenuController;
            _confirmPopupController = confirmPopupController;
            _gameStatsManager = gameStatsManager;
        }

        public override async UniTask Show()
        {
            View = await _popupManager.ShowPopup<MainMenuView>(PopupType.MainMenu);
            View.Configure(HasActiveSave(), _audioManager);
            View.OnNewGame += HandleNewGame;
            View.OnContinue += HandleContinue;
            View.OnSettings += HandleSettings;
            View.OnExit += HandleExit;
        }

        public override void Hide()
        {
            if (View != null)
            {
                View.OnNewGame -= HandleNewGame;
                View.OnContinue -= HandleContinue;
                View.OnSettings -= HandleSettings;
                View.OnExit -= HandleExit;
            }
            _popupManager.HidePopup(PopupType.MainMenu);
        }

        private void HandleNewGame()
        {
            if (HasActiveSave())
                ConfirmNewGame().Forget();
            else
                _stateMachine.Enter<MatchMakingState>().Forget();
        }

        private async UniTaskVoid ConfirmNewGame()
        {
            var confirmed = await _confirmPopupController.Show(
                "Starting New Game will erase your progress. Proceed?");
            if (confirmed)
                _stateMachine.Enter<MatchMakingState>().Forget();
        }

        private void HandleContinue()
        {
            if (_gameStatsManager.Data.CurrentMatch.IsMatchInProgress)
                _stateMachine.Enter<ContinueMatchState>().Forget();
            else
                _stateMachine.Enter<MatchMakingState>().Forget();
        }

        private void HandleSettings() => _settingsMenuController.Show().Forget();

        private void HandleExit()
        {
            ConfirmExit().Forget();
        }

        private async UniTaskVoid ConfirmExit()
        {
            var confirmed = await _confirmPopupController.Show("Want to exit?");
            if (confirmed)
                Application.Quit();
        }

        private bool HasActiveSave()
        {
            if (_gameStatsManager.Data.CurrentMatch.IsMatchInProgress)
                return true;

            var stats = _gameStatsManager.Data.LifetimeStats;
            return stats.TotalMatchWins + stats.TotalMatchLosses > 0;
        }
    }
}
