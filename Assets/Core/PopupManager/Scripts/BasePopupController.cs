using Cysharp.Threading.Tasks;

namespace Core.PopupManager
{
    public abstract class BasePopupController<T> where T : BasePopupView
    {
        protected T View;

        public virtual UniTask Show() => UniTask.CompletedTask;

        public virtual void Hide() { }
    }
}