using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class PlayerSkillsState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;

        [Inject]
        public PlayerSkillsState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
        }

        public async UniTask EnterState()
        {
            var choice = await _gameUIController.WaitForPlayerSkillChoice();

            if (!choice.IsCompare)
            {
                // Apply skill effect — placeholder
                // hook: OnPlayerSkillUsed(choice)
            }

            _gameUIController.HideSkillPanel();
            await _stateMachine.Enter<RoundFinishState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
