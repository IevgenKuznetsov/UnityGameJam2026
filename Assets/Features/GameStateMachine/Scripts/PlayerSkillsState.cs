using Core.GameStatsManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Dices;
using Features.GameLogic;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class PlayerSkillsState : IState
    {
        private const int SkillAbuseThreshold = 5;
        private const int SkillAbuseChance = 40;

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly ModifierService _modifierService;

        [Inject]
        public PlayerSkillsState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            IGameStatsManager gameStatsManager,
            MonologService monologService,
            MatchSettingsHolder settingsHolder,
            ModifierService modifierService)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _gameStatsManager = gameStatsManager;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
            _modifierService = modifierService;
        }

        public async UniTask EnterState()
        {
            _gameUIController.ShowCloseButton();

            if (_gameUIController.ForfeitConfirmed)
            {
                await _stateMachine.Enter<ForfeitState>();
                return;
            }

            PlayerSkillChoice choice;
            try
            {
                choice = await _gameUIController.WaitForPlayerSkillChoice(_matchController.PlayerLuck);
            }
            catch (System.OperationCanceledException)
            {
                if (_gameUIController.ForfeitConfirmed)
                {
                    await _stateMachine.Enter<ForfeitState>();
                    return;
                }
                throw;
            }

            if (!choice.IsCompare)
            {
                var skill = IndexToModifier(choice.SkillIndex);

                if (skill != DiceSkill.None && _matchController.CanAffordSkill(true, skill))
                {
                    _matchController.SpendSkillCost(true, skill);
                    _gameUIController.UpdateStats(
                        _matchController.PlayerHealth,
                        _matchController.PlayerLuck,
                        _matchController.EnemyHealth,
                        _matchController.EnemyLuck);

                    // Gesture + aura
                    await _matchController.PlayPlayerSkillGesture(skill);
                    await UniTask.Delay(MatchConstants.PlayerSkillDelayMs);

                    // Record and execute skill
                    _gameStatsManager.RecordSkillUsed(skill);
                    await ApplySkill(skill);

                    await _matchController.EndPlayerSkillGesture(skill);

                    // Skill abuse monolog
                    await TryShowSkillAbuseMonolog(skill);

                    // Check luck boundaries immediately after spending luck
                    await LuckBoundaryHelper.CheckAndResetLuck(
                        _matchController, _gameUIController, _monologService, _settingsHolder.Current, true,
                        _modifierService, _settingsHolder.Current.DynamicModifierPool);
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

        private async UniTask TryShowSkillAbuseMonolog(DiceSkill skill)
        {
            if (skill != DiceSkill.KickTable)
                return;

            var match = _gameStatsManager.Data.CurrentMatch;
            if (match.KickUsed > SkillAbuseThreshold)
                await _monologService.ShowMonolog(MonologuePlace.KickAbuse, _settingsHolder.Current, chance: SkillAbuseChance);
        }
    }
}
