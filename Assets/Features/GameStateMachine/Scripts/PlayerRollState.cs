using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Gestures;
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
            // Open hand — attract dice
            await _matchController.SetPlayerGesture(GestureType.OpenHand);
            await _matchController.MovePlayerDiceToHand();

            // Dice arrived — close hand
            await _matchController.SetPlayerGesture(GestureType.Fist);

            // Wait for first player action (Bless, Curse, or Roll)
            var action = await _gameUIController.WaitForPlayerRollAction();

            DiceModifier modifier = DiceModifier.None;

            if (action == PlayerDiceAction.Bless || action == PlayerDiceAction.Curse)
            {
                modifier = action == PlayerDiceAction.Bless ? DiceModifier.Bless : DiceModifier.Curse;

                // Play skill gesture + aura for 2 seconds
                await _matchController.PlayPlayerSkillGesture(modifier);

                // Apply the modifier
                if (modifier == DiceModifier.Bless)
                    _matchController.ApplyBless(true);
                else
                    _matchController.ApplyCurse(true);

                await UniTask.Delay(MatchConstants.PlayerSkillDelayMs);

                // Reset hand aura but keep fist — dice aura persists until round end
                await _matchController.ResetPlayerAura();

                // Show only Roll button and wait
                await _gameUIController.WaitForRollConfirm();
            }

            // Fist — shake dice
            await _matchController.SetPlayerGesture(GestureType.Fist);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Throw gesture
            await _matchController.SetPlayerGesture(GestureType.Throw);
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

            // Reset hand after throw
            await _matchController.SetPlayerGesture(GestureType.Idle);
            await _matchController.ResetPlayerAura();

            await _stateMachine.Enter<EnemySkillsState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
