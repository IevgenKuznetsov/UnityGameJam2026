using VContainer;

namespace Core.PopupManager
{
    public abstract class BasePopupController<T> : BasePopupView where T : BasePopupView
    {
        protected T View;

        public virtual void Show()
        {
            
        }

        public virtual void Hide()
        {
            
        }
        
        
    }
}