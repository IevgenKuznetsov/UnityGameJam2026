using Cysharp.Threading.Tasks;
using VContainer;

namespace Core.StateMachine.Scripts
{
    public class GameStateMachine : IStateMachine
    {
        private IExitableState _activeState;
        private IObjectResolver _resolver;

        private bool _isBusy;

        [Inject]
        public GameStateMachine(IObjectResolver objectResolver)
        {
            _resolver = objectResolver;
        }

        public void SetResolver(IObjectResolver resolver)
        {
            _resolver = resolver;
        }
        
        public async UniTask Enter<TState>() 
            where TState : class, IState
        {
            _isBusy = true;
            var state = await ChangeState<TState>() as IState;
            await state.EnterState();
            _isBusy = false;
        }


        public async UniTask EnterWithPayload<TState, TPayload>(TPayload payload)
            where TState : class, IPayloadState<TPayload> 
            where TPayload : class, IPayload
        {
            _isBusy = true;
            var state = await ChangeState<TState>() as IPayloadState<TPayload>;
            await state.EnterState(payload);
            _isBusy = false;
        }

        private async UniTask<TState> ChangeState<TState>() where TState : class, IExitableState
        {
            if (_activeState != null)
                await _activeState.ExitState();
            
            _activeState = GetState<TState>();
            return _activeState as TState;
        }
        
        private IExitableState GetState<TState>() where TState : IExitableState 
            => _resolver.Resolve<TState>();
    }
}