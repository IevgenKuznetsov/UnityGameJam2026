using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.Dices;
using Features.GameLogic;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using static Features.GameLogic.LuckBoundaryHelper;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.GameStateMachine.Scripts
{
    public class EnemySkillsState : IState
    {
        private const int EnemySkillLuckThreshold = 3;
        private const int RerollDistanceThreshold = 3;
        private const int KickChancePercent = 10;

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly ModifierService _modifierService;

        [Inject]
        public EnemySkillsState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            MonologService monologService,
            MatchSettingsHolder settingsHolder,
            ModifierService modifierService)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
            _modifierService = modifierService;
        }

        public async UniTask EnterState()
        {
            _gameUIController.HideCloseButton();
            await UniTask.Delay(MatchConstants.EnemySkillDelayMs);

            // Enemy post-roll skill decision
            var enemyLuck = _matchController.EnemyLuck;
            var enemySum = _matchController.GetEnemyRollSum();
            var playerSum = _matchController.GetPlayerRollSum();
            var luckyNumber = _matchController.LuckyNumber;
            var enemyDist = System.Math.Abs(enemySum - luckyNumber);
            var playerDist = System.Math.Abs(playerSum - luckyNumber);

            // Only use skills if enemy is farther from lucky number than player
            if (enemyLuck > EnemySkillLuckThreshold && enemyDist >= RerollDistanceThreshold
                && enemyDist > playerDist)
            {
                // 10% chance to kick table instead of reroll
                if (Random.Range(0, 100) < KickChancePercent
                    && _matchController.CanAffordSkill(false, DiceSkill.KickTable))
                {
                    await ExecuteEnemySkill(DiceSkill.KickTable);
                }
                else
                {
                    // Reroll the die that contributes worse to the sum
                    var rerollSkill = PickWorseRerollDie();
                    if (rerollSkill != DiceSkill.None
                        && _matchController.CanAffordSkill(false, rerollSkill))
                    {
                        await ExecuteEnemySkill(rerollSkill);
                    }
                }
            }

            // Check luck boundaries immediately after enemy skill spend
            await CheckAndResetLuck(
                _matchController, _gameUIController, _monologService, _settingsHolder.Current, false,
                _modifierService, _settingsHolder.Current.DynamicModifierPool);

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck);

            await _stateMachine.Enter<PlayerSkillsState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }

        private async UniTask ExecuteEnemySkill(DiceSkill skill)
        {
            _matchController.SpendSkillCost(false, skill);
            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck);
            await _matchController.PlayEnemySkillGesture(skill);
            await UniTask.Delay(MatchConstants.EnemySkillDelayMs);

            switch (skill)
            {
                case DiceSkill.RerollLeft:
                {
                    var newFace = await _matchController.RerollDice(false, 0);
                    var results = _matchController.GetEnemyRollResults();
                    results[0] = newFace;
                    _matchController.SetEnemyRollResult(results);
                    break;
                }
                case DiceSkill.RerollRight:
                {
                    var newFace = await _matchController.RerollDice(false, 1);
                    var results = _matchController.GetEnemyRollResults();
                    results[1] = newFace;
                    _matchController.SetEnemyRollResult(results);
                    break;
                }
                case DiceSkill.KickTable:
                {
                    var allResults = await _matchController.KickTable();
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

            await _matchController.EndEnemySkillGesture(skill);
        }

        private DiceSkill PickWorseRerollDie()
        {
            var results = _matchController.GetEnemyRollResults();
            if (results == null || results.Length < 2)
                return DiceSkill.None;

            int luckyNumber = _matchController.LuckyNumber;
            int val0 = MatchModel.GetFaceValue(results[0]);
            int val1 = MatchModel.GetFaceValue(results[1]);

            // Pick the die whose removal brings the remaining die closer to half the lucky number
            // i.e. the die that contributes more distance from the target
            int halfTarget = luckyNumber / 2;
            int dist0 = System.Math.Abs(val0 - halfTarget);
            int dist1 = System.Math.Abs(val1 - halfTarget);

            return dist0 >= dist1 ? DiceSkill.RerollLeft : DiceSkill.RerollRight;
        }
    }
}
