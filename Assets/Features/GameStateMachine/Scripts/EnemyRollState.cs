using System.Collections.Generic;
using Core.GameStatsManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Gestures;
using Features.Modifiers;
using Features.MonologSystem;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.GameStateMachine.Scripts
{
    public class EnemyRollState : IState
    {
        private const int EnemySkillLuckThreshold = 3;
        private const int CurseLuckyNumber = 5;
        private const int BlessLuckyNumberThreshold = 8;

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly ModifierService _modifierService;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        
        private List<ModifierConfig> _expired;

        [Inject]
        public EnemyRollState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            IGameStatsManager gameStatsManager,
            ModifierService modifierService,
            MonologService monologService,
            MatchSettingsHolder settingsHolder)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _gameStatsManager = gameStatsManager;
            _modifierService = modifierService;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
        }

        public async UniTask EnterState()
        {
            _gameUIController.HideCloseButton();

            if (_gameUIController.ForfeitRequested)
            {
                _gameUIController.ForfeitReturnState = typeof(EnemyRollState);
                await _stateMachine.Enter<ForfeitState>();
                return;
            }

            _gameStatsManager.Data.CurrentMatch.RoundsPlayed++;
            _gameStatsManager.SnapshotRound(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck,
                _matchController.LuckyNumber,
                _gameStatsManager.Data.CurrentMatch.RoundsPlayed);
            await _gameStatsManager.Save();

            TickModifiers();

            _gameUIController.HideAllDiceResults();

            // Player hand rests during enemy turn
            await _matchController.SetPlayerGesture(GestureType.Idle);

            // Wave greeting
            await _matchController.SetEnemyGesture(GestureType.Wave);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Lucky number — reuse restored value on first round of a continued match
            int luckyNumber;
            if (_matchController.HasRestoredLuckyNumber)
            {
                luckyNumber = _matchController.LuckyNumber;
                _matchController.ClearRestoredLuckyNumber();
            }
            else
            {
                luckyNumber = Random.Range(MatchConstants.LuckyNumberMin, MatchConstants.LuckyNumberMax + 1);
            }
            _matchController.SetLuckyNumber(luckyNumber);
            await _matchController.RevealLuckyNumber(luckyNumber);

            // Open hand — attract dice
            await _matchController.SetEnemyGesture(GestureType.OpenHand);
            await _matchController.MoveEnemyDiceToHand();

            // Enemy pre-roll skill decision
            var preRollSkill = DecideEnemyPreRollSkill(luckyNumber);
            if (preRollSkill != DiceSkill.None && _matchController.CanAffordSkill(false, preRollSkill))
            {
                _matchController.SpendSkillCost(false, preRollSkill);
                _gameUIController.UpdateStats(
                    _matchController.PlayerHealth,
                    _matchController.PlayerLuck,
                    _matchController.EnemyHealth,
                    _matchController.EnemyLuck);
                await _matchController.PlayEnemySkillGesture(preRollSkill);

                if (preRollSkill == DiceSkill.Bless)
                    _matchController.ApplyBless(false);
                else
                    _matchController.ApplyCurse(false);

                await UniTask.Delay(MatchConstants.EnemySkillDelayMs);
                await _matchController.ResetEnemyAura();

                // Check luck boundaries immediately after spending luck
                await LuckBoundaryHelper.CheckAndResetLuck(
                    _matchController, _gameUIController, _monologService, _settingsHolder.Current, false,
                    _modifierService, _settingsHolder.Current.DynamicModifierPool);

                _gameUIController.UpdateStats(
                    _matchController.PlayerHealth,
                    _matchController.PlayerLuck,
                    _matchController.EnemyHealth,
                    _matchController.EnemyLuck);
            }

            // Fist — shake dice (plays shuffle sound)
            await _matchController.SetEnemyGesture(GestureType.Fist);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Throw gesture
            _gameUIController.ShowEnemyDiceResults();
            await _matchController.SetEnemyGesture(GestureType.Throw);
            var results = await _matchController.ThrowEnemyDice();
            _matchController.SetEnemyRollResult(results);

            // Reset hand and aura after throw
            await _matchController.SetEnemyGesture(GestureType.Idle);
            await _matchController.ResetEnemyAura();

            // Set lucky flags before modifier evaluation — clear player flag so it doesn't carry over
            var enemySum = _matchController.GetEnemyRollSum();
            _gameStatsManager.Data.CurrentRound.EnemyRolledLucky = enemySum == luckyNumber;
            _gameStatsManager.Data.CurrentRound.PlayerRolledLucky = false;

            await EvaluateModifiers();
            var enemyDist = System.Math.Abs(enemySum - luckyNumber);
            if (enemyDist < 3)
                await _monologService.ShowMonolog(MonologuePlace.EnemyRollGood, _settingsHolder.Current, chance: 40);
            else if (enemyDist > 6)
                await _monologService.ShowMonolog(MonologuePlace.EnemyRollBad, _settingsHolder.Current, chance: 40);

            await _stateMachine.Enter<PlayerRollState>();
        }

        private DiceSkill DecideEnemyPreRollSkill(int luckyNumber)
        {
            int enemyLuck = _matchController.EnemyLuck;
            if (enemyLuck <= EnemySkillLuckThreshold)
                return DiceSkill.None;

            if (luckyNumber == CurseLuckyNumber)
                return DiceSkill.Curse;

            if (luckyNumber > BlessLuckyNumberThreshold)
                return DiceSkill.Bless;

            return DiceSkill.None;
        }

        private void TickModifiers()
        {
            // Tick temporal modifiers — remove expired ones
            _expired = _modifierService.TickRound();
            foreach (var mod in _expired)
                _gameUIController.RemoveModifierIcon(mod);
        }

        private async UniTask EvaluateModifiers()
        {
            // Evaluate dynamic modifiers
            var stats = _gameStatsManager.Data;
            var newDynamic = _modifierService.EvaluateDynamic(
                _settingsHolder.Current.DynamicModifierPool,
                stats.LifetimeStats,
                stats.CurrentMatch,
                stats.CurrentRound);

            foreach (var mod in newDynamic)
            {
                if (!string.IsNullOrEmpty(mod.MonologId))
                    await _monologService.ShowMonolog(mod.MonologId);

                _modifierService.ActivateModifier(mod);
                _gameUIController.AddModifierIcon(mod);
                stats.CurrentMatch.ActiveModifiers.Add(mod.Id);

                // When a dice-set override is added, remove the NormalDice icon
                if (HasDiceSetEffect(mod))
                    RemoveNormalDiceIcon();
            }

            // Re-apply stat deltas if anything changed
            if (_expired.Count > 0 || newDynamic.Count > 0)
            {
                _matchController.ApplyModifierStatDeltas();
                _gameUIController.SetModifierData(_modifierService.RuntimeData);
                _gameUIController.UpdateStats(
                    _matchController.PlayerHealth,
                    _matchController.PlayerLuck,
                    _matchController.EnemyHealth,
                    _matchController.EnemyLuck);
            }
        }

        private static bool HasDiceSetEffect(ModifierConfig config)
        {
            foreach (var effect in config.Effects)
            {
                if (effect is DiceSetEffect)
                    return true;
            }
            return false;
        }

        private void RemoveNormalDiceIcon()
        {
            foreach (var active in _modifierService.ActiveModifiers)
            {
                foreach (var effect in active.Config.Effects)
                {
                    if (effect is DiceSetEffect diceEffect && diceEffect.DiceSet == DiceSetType.Normal)
                    {
                        _gameUIController.RemoveModifierIcon(active.Config);
                        return;
                    }
                }
            }
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
