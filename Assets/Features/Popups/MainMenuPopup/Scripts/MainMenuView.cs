using System;
using Core.AudioManager;
using Core.PopupManager;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace Features.Popups.MainMenuPopup
{
    public class MainMenuView : BasePopupView
    {
        public Action OnNewGame;
        public Action OnContinue;
        public Action OnSettings;
        public Action OnCredits;
        public Action OnExit;

        #if UNITY_EDITOR
        [ValueDropdown("@AudioClipsHolder.GetAllClipNames()")]
        #endif
        [SerializeField] private string _clickSound;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _exitButton;
        
        private AudioManager _audioManager;
        
        public void Configure(bool hasSavedGame, AudioManager audioManager)
        {
            _continueButton.gameObject.SetActive(hasSavedGame);
            _audioManager = audioManager;
        }

        private void OnEnable()
        {
            _newGameButton.onClick.AddListener(HandleNewGameClicked);
            _continueButton.onClick.AddListener(HandleContinueClicked);
            _settingsButton.onClick.AddListener(HandleSettingsClicked);
            _creditsButton.onClick.AddListener(HandleCreditsClicked);
            _exitButton.onClick.AddListener(HandleExitClicked);
        }

        private void HandleCreditsClicked()
        {
            _audioManager.PlaySound(_clickSound);
            OnCredits?.Invoke();
        }

        private void HandleSettingsClicked()
        {
            _audioManager.PlaySound(_clickSound);
            OnSettings?.Invoke();
        }

        private void HandleContinueClicked()
        {
            _audioManager.PlaySound(_clickSound);
            OnContinue?.Invoke();
        }

        private void HandleExitClicked()
        {
            _audioManager.PlaySound(_clickSound);
            OnExit?.Invoke();
        }

        private void HandleNewGameClicked()
        {
            _audioManager.PlaySound(_clickSound);
            OnNewGame?.Invoke();
        }
    }
}