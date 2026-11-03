using Cysharp.Threading.Tasks;

namespace Core.StateMachine
{
    public interface IState : IExitableState
    {
        public UniTask EnterState();
    }
}