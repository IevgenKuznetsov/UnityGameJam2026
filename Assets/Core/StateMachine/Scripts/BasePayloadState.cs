using Cysharp.Threading.Tasks;

namespace Core.StateMachine.Scripts
{
    public abstract class BasePayloadState<TPayload> : IPayloadState<TPayload> where TPayload : IPayload
    {
        protected TPayload Payload;
        
        public async UniTask ExitState()
        {
            await BeforeExit();
            Exit();
        }

        public async UniTask EnterState(TPayload payload)
        {
            Payload = payload;
            await BeforeEnter();
            Enter();
        }
        
        protected abstract void Enter();
        protected abstract void Exit();

        protected virtual UniTask BeforeEnter() =>
            UniTask.CompletedTask;
        
        protected virtual UniTask BeforeExit() =>
            UniTask.CompletedTask;
    }
}