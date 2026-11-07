using Core.StateMachine;
using Cysharp.Threading.Tasks;

namespace Features.GameStateMachine.Scripts
{
    public class EnemyRollState : IPayloadState<TurnPayload>
    {
        public async UniTask EnterState(TurnPayload payload)
        {
            
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}