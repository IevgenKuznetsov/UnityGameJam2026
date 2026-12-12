using Cysharp.Threading.Tasks;
using VContainer;

namespace Core.StateMachine
{
    public interface IStateMachine
    {
        public UniTask Enter<TState>()
            where TState : class, IState;

        public UniTask EnterWithPayload<TState, TPayload>(TPayload payload)
            where TState : class, IPayloadState<TPayload>
            where TPayload : class, IPayload;

        void SetResolver(IObjectResolver resolver);
    }
}