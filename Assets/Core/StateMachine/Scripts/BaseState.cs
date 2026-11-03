using Cysharp.Threading.Tasks;

namespace Core.StateMachine.Scripts
{
    public abstract class BaseState : IState
    {
        public async UniTask ExitState()
        {
            await BeforeExit();
            Exit();
        }

        public async UniTask EnterState()
        {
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