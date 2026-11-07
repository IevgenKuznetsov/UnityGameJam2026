using System;
using Core.PopupManager;
using VContainer;

namespace Features.Popups.MainMenuPopup
{
    public class MainMenuController : BasePopupController<MainMenuView>
    {
        private readonly IPopupManager _popupManager;
        

        [Inject]
        public MainMenuController(IPopupManager popupManager)
        {
            _popupManager = popupManager;
            
        }
        
        public override void Show()
        {
            
            _popupManager.ShowPopup<MainMenuView>(PopupType.MainMenu);
        }

        public override void Hide()
        {
            
        }
    }
}