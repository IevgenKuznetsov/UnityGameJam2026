using Core.AudioManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Popups.MainMenuPopup;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MainMenuState : IState
    {
        private const string MainMenuMusic = "MainMenu";
        private readonly MainMenuController _mainMenuController;
        private readonly AudioManager _audioManager;

        [Inject]
        public MainMenuState(MainMenuController mainMenuController, AudioManager audioManager)
        {
            _mainMenuController = mainMenuController;
            _audioManager = audioManager;
        }

        public async UniTask EnterState()
        {
            await _mainMenuController.Show();
            await UniTask.WaitUntil(() => _audioManager.IsInitialized);
            _audioManager.PlayMusic(MainMenuMusic);
            _audioManager.PreloadRemainingMusic().Forget();
        }

        public UniTask ExitState()
        {
            _mainMenuController.Hide();
            return UniTask.CompletedTask;
        }
    }
}