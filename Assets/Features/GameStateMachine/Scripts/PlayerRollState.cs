using Core.StateMachine;
using Cysharp.Threading.Tasks;

namespace Features.GameStateMachine.Scripts
{
    public class PlayerRollState : IState
    {
        public async UniTask EnterState()
        {
            
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}