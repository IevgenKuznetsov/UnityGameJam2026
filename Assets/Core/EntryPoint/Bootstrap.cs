using Core.StateMachine;
using Features.GameStateMachine.Scripts;
using UnityEngine;
using VContainer;

namespace Core.EntryPoint
{
    public class Bootstrap : MonoBehaviour
    {
        private IStateMachine _stateMachine;

        [Inject]
        public void Construct(IStateMachine stateMachine)
        {
            DontDestroyOnLoad(this);
            _stateMachine = stateMachine;
            
            StartGame();
        }

        private void StartGame()
        {
            _stateMachine.Enter<InitState>();
        }
    }
}