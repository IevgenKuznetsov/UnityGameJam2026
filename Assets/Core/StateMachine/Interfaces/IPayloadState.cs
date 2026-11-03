using Cysharp.Threading.Tasks;

namespace Core.StateMachine
{
    public interface IPayloadState<in TPayload> : IExitableState where TPayload : IPayload
    {
        public UniTask EnterState(TPayload payload);
    }
}