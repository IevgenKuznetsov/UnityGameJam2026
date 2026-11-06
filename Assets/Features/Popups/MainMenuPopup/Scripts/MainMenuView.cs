using System;
using Core.PopupManager;

namespace Features.Popups.MainMenuPopup
{
    public class MainMenuView : BasePopupView
    {
        public Action OnNewGame;
        public Action OnContinue;
        public Action OnSettings;
        public Action OnCredits;
        public Action OnExit;
        
    }
}