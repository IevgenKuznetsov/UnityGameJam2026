using Core.AudioManager;
using Core.PopupManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameStateMachine.Scripts;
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

        [Inject]
        public MainMenuController(IPopupManager popupManager, IStateMachine stateMachine, AudioManager audioManager,
            SettingsMenuController settingsMenuController)
        {
            _popupManager = popupManager;
            _stateMachine = stateMachine;
            _audioManager = audioManager;
            _settingsMenuController = settingsMenuController;
        }

        public override async UniTask Show()
        {
            View = await _popupManager.ShowPopup<MainMenuView>(PopupType.MainMenu);
            View.Configure(hasSavedGame: false, _audioManager);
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

        private void HandleNewGame() => _stateMachine.Enter<MatchMakingState>().Forget();
        private void HandleContinue() => _stateMachine.Enter<MatchMakingState>().Forget();
        private void HandleSettings() => _settingsMenuController.Show().Forget();
        private void HandleExit() => Application.Quit();
    }
}
