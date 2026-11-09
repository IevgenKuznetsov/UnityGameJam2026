using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class PlayerRollState : IState
    {
        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;

        [Inject]
        public PlayerRollState(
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
            await _matchController.MovePlayerDiceToHand();

            var modifier = await _gameUIController.WaitForPlayerRollAction();

            var results = await _matchController.ThrowPlayerDice(modifier);
            _matchController.SetPlayerRollResult(results);

            // Apply special face effects (Skull/Heart/Luck) for both sides immediately
            _matchController.ApplySpecialFaces();

            _gameUIController.HideRollPanel();

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            await _stateMachine.Enter<EnemySkillsState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
