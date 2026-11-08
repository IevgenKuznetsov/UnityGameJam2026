using Core.AudioManager;
using Core.PopupManager;
using Cysharp.Threading.Tasks;
using VContainer;

namespace Features.Popups.SettingsMenuPopup
{
    public class SettingsMenuController : BasePopupController<SettingsMenuView>
    {
        private readonly IPopupManager _popupManager;
        private readonly AudioManager _audioManager;

        [Inject]
        public SettingsMenuController(IPopupManager popupManager, AudioManager audioManager)
        {
            _popupManager = popupManager;
            _audioManager = audioManager;
        }

        public override async UniTask Show()
        {
            View = await _popupManager.ShowPopup<SettingsMenuView>(PopupType.SettingsMenu);
            View.SetInitialValues(
                _audioManager.GetMasterVolume(),
                _audioManager.GetVolume(AudioType.Sfx),
                _audioManager.GetVolume(AudioType.Music),
                _audioManager.GetVolume(AudioType.Voice));
            View.OnMasterVolumeChanged += _audioManager.ChangeMasterVolume;
            View.OnSoundVolumeChanged += HandleSoundVolumeChanged;
            View.OnMusicVolumeChanged += HandleMusicVolumeChanged;
            View.OnVoiceVolumeChanged += HandleVoiceVolumeChanged;
            View.OnClose += Hide;
        }

        public override void Hide()
        {
            _audioManager.PlayClick();
            if (View != null)
            {
                View.OnMasterVolumeChanged -= _audioManager.ChangeMasterVolume;
                View.OnSoundVolumeChanged -= HandleSoundVolumeChanged;
                View.OnMusicVolumeChanged -= HandleMusicVolumeChanged;
                View.OnVoiceVolumeChanged -= HandleVoiceVolumeChanged;
                View.OnClose -= Hide;
            }
            _popupManager.HidePopup(PopupType.SettingsMenu);
        }

        private void HandleSoundVolumeChanged(float volume) => _audioManager.ChangeVolume(volume, AudioType.Sfx);
        private void HandleMusicVolumeChanged(float volume) => _audioManager.ChangeVolume(volume, AudioType.Music);
        private void HandleVoiceVolumeChanged(float volume) => _audioManager.ChangeVolume(volume, AudioType.Voice);
    }
}
