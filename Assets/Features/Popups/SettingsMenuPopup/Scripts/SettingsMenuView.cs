using System;
using Core.PopupManager;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Popups.SettingsMenuPopup
{
    public class SettingsMenuView : BasePopupView
    {
        public Action OnClose;
        public Action<float> OnMasterVolumeChanged;
        public Action<float> OnSoundVolumeChanged;
        public Action<float> OnMusicVolumeChanged;
        public Action<float> OnVoiceVolumeChanged;

        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _soundSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _voiceSlider;
        [SerializeField] private Button _closeButton;

        private void OnEnable()
        {
            _masterSlider.onValueChanged.AddListener(v => OnMasterVolumeChanged?.Invoke(v));
            _soundSlider.onValueChanged.AddListener(v => OnSoundVolumeChanged?.Invoke(v));
            _musicSlider.onValueChanged.AddListener(v => OnMusicVolumeChanged?.Invoke(v));
            _voiceSlider.onValueChanged.AddListener(v => OnVoiceVolumeChanged?.Invoke(v));
            _closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDisable()
        {
            _masterSlider.onValueChanged.RemoveAllListeners();
            _soundSlider.onValueChanged.RemoveAllListeners();
            _musicSlider.onValueChanged.RemoveAllListeners();
            _voiceSlider.onValueChanged.RemoveAllListeners();
            _closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        public void SetInitialValues(float master, float sound, float music, float voice)
        {
            _masterSlider.SetValueWithoutNotify(master);
            _soundSlider.SetValueWithoutNotify(sound);
            _musicSlider.SetValueWithoutNotify(music);
            _voiceSlider.SetValueWithoutNotify(voice);
        }

        private void HandleCloseClicked() => OnClose?.Invoke();
    }
}
