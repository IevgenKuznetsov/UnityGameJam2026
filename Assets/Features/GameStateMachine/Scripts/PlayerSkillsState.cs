using Core.GameStatsManager;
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
        private readonly IGameStatsManager _gameStatsManager;

        [Inject]
        public PlayerSkillsState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            IGameStatsManager gameStatsManager)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _gameStatsManager = gameStatsManager;
        }

        public async UniTask EnterState()
        {
            var choice = await _gameUIController.WaitForPlayerSkillChoice(_matchController.PlayerLuck);

            if (!choice.IsCompare)
            {
                var skill = IndexToModifier(choice.SkillIndex);

                if (skill != DiceSkill.None && _matchController.CanAffordSkill(true, skill))
                {
                    _matchController.SpendSkillCost(true, skill);

                    // Gesture + aura
                    await _matchController.PlayPlayerSkillGesture(skill);
                    await UniTask.Delay(MatchConstants.PlayerSkillDelayMs);

                    // Record and execute skill
                    _gameStatsManager.RecordSkillUsed(skill);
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

        private async UniTask ApplySkill(DiceSkill skill)
        {
            switch (skill)
            {
                case DiceSkill.RerollLeft:
                {
                    var newFace = await _matchController.RerollDice(true, 0);
                    var results = _matchController.GetPlayerRollResults();
                    results[0] = newFace;
                    _matchController.SetPlayerRollResult(results);
                    break;
                }
                case DiceSkill.RerollRight:
                {
                    var newFace = await _matchController.RerollDice(true, 1);
                    var results = _matchController.GetPlayerRollResults();
                    results[1] = newFace;
                    _matchController.SetPlayerRollResult(results);
                    break;
                }
                case DiceSkill.KickTable:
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

        private static DiceSkill IndexToModifier(int index)
        {
            return index switch
            {
                0 => DiceSkill.RerollLeft,
                1 => DiceSkill.RerollRight,
                2 => DiceSkill.KickTable,
                _ => DiceSkill.None
            };
        }
    }
}
