using Core.StateMachine;
using Features.Dices;

namespace Features.GameStateMachine.Scripts
{
    public class TurnPayload : IPayload
    {
        public DiceFaceType[] _throwResult;
    }
}