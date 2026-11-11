using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Dices;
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
                var skill = IndexToModifier(choice.SkillIndex);

                if (skill != DiceModifier.None && _matchController.CanAffordSkill(true, skill))
                {
                    _matchController.SpendSkillCost(true, skill);

                    // Gesture + aura
                    await _matchController.PlayPlayerSkillGesture(skill);
                    await UniTask.Delay(MatchConstants.PlayerSkillDelayMs);

                    // Execute skill
                    await ApplySkill(skill);

                    await _matchController.EndPlayerSkillGesture(skill);
                }
            }

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            await _stateMachine.Enter<RoundFinishState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }

        private async UniTask ApplySkill(DiceModifier skill)
        {
            switch (skill)
            {
                case DiceModifier.RerollLeft:
                {
                    var newFace = await _matchController.RerollDice(true, 0);
                    var results = _matchController.GetPlayerRollResults();
                    results[0] = newFace;
                    _matchController.SetPlayerRollResult(results);
                    break;
                }
                case DiceModifier.RerollRight:
                {
                    var newFace = await _matchController.RerollDice(true, 1);
                    var results = _matchController.GetPlayerRollResults();
                    results[1] = newFace;
                    _matchController.SetPlayerRollResult(results);
                    break;
                }
                case DiceModifier.KickTable:
                {
                    var allResults = await _matchController.KickTable();
                    // First DicePerSide are player, rest are enemy
                    var playerResults = new DiceFaceType[MatchConstants.DicePerSide];
                    var enemyResults = new DiceFaceType[MatchConstants.DicePerSide];
                    for (int i = 0; i < MatchConstants.DicePerSide; i++)
                        playerResults[i] = allResults[i];
                    for (int i = 0; i < MatchConstants.DicePerSide; i++)
                        enemyResults[i] = allResults[MatchConstants.DicePerSide + i];
                    _matchController.SetPlayerRollResult(playerResults);
                    _matchController.SetEnemyRollResult(enemyResults);
                    break;
                }
            }
        }

        private static DiceModifier IndexToModifier(int index)
        {
            return index switch
            {
                0 => DiceModifier.RerollLeft,
                1 => DiceModifier.RerollRight,
                2 => DiceModifier.KickTable,
                _ => DiceModifier.None
            };
        }
    }
}
