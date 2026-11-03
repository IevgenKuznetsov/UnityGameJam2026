using Cysharp.Threading.Tasks;

namespace Core.StateMachine
{
    public interface IExitableState
    {
        public UniTask ExitState();
    }
}