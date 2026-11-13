using System;
using Core.AudioManager;
using Core.PopupManager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Popups.ConfirmPopup
{
    public class ConfirmPopupView : BasePopupView
    {
        public Action OnConfirm;
        public Action OnCancel;

        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private Button _yesButton;
        [SerializeField] private Button _noButton;

        private AudioManager _audioManager;

        public void Configure(string message, AudioManager audioManager)
        {
            _messageText.text = message;
            _audioManager = audioManager;
        }

        private void OnEnable()
        {
            _yesButton.onClick.AddListener(HandleYesClicked);
            _noButton.onClick.AddListener(HandleNoClicked);
        }

        private void OnDisable()
        {
            _yesButton.onClick.RemoveListener(HandleYesClicked);
            _noButton.onClick.RemoveListener(HandleNoClicked);
        }

        private void HandleYesClicked()
        {
            _audioManager?.PlayClick();
            OnConfirm?.Invoke();
        }

        private void HandleNoClicked()
        {
            _audioManager?.PlayClick();
            OnCancel?.Invoke();
        }
    }
}
