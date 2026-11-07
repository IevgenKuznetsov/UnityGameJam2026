using System;
using Cysharp.Threading.Tasks;

namespace Core.PopupManager
{
    public interface IPopupManager
    {
        UniTask ShowPopup<T>(PopupType popupType) where T : BasePopupView;
        void HidePopup(PopupType popupType);
        event Action<PopupType> OnShow;
        event Action<PopupType> OnHide;
    }
}