using Core.AudioManager;
using Core.PopupManager;
using Cysharp.Threading.Tasks;
using VContainer;

namespace Features.Popups.ConfirmPopup
{
    public class ConfirmPopupController : BasePopupController<ConfirmPopupView>
    {
        private readonly IPopupManager _popupManager;
        private readonly AudioManager _audioManager;

        private UniTaskCompletionSource<bool> _resultSource;

        [Inject]
        public ConfirmPopupController(IPopupManager popupManager, AudioManager audioManager)
        {
            _popupManager = popupManager;
            _audioManager = audioManager;
        }

        public async UniTask<bool> Show(string message)
        {
            View = await _popupManager.ShowPopup<ConfirmPopupView>(PopupType.ConfirmationMenu);
            View.Configure(message, _audioManager);

            _resultSource = new UniTaskCompletionSource<bool>();
            View.OnConfirm += HandleConfirm;
            View.OnCancel += HandleCancel;

            var result = await _resultSource.Task;
            Hide();
            return result;
        }

        public override void Hide()
        {
            if (View != null)
            {
                View.OnConfirm -= HandleConfirm;
                View.OnCancel -= HandleCancel;
            }
            _popupManager.HidePopup(PopupType.ConfirmationMenu);
            View = null;
        }

        private void HandleConfirm() => _resultSource?.TrySetResult(true);
        private void HandleCancel() => _resultSource?.TrySetResult(false);
    }
}
