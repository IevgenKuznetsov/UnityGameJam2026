using Core.AudioManager;
using Core.GameStatsManager;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Gestures;
using Features.Modifiers;
using Features.MonologSystem;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class PlayerRollState : IState
    {
        private const int SkillAbuseThreshold = 5;
        private const int SkillAbuseChance = 50;
        private const int RollMonologChance = 40;

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly MonologService _monologService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly ModifierService _modifierService;
        private readonly AudioManager _audioManager;

        [Inject]
        public PlayerRollState(
            IStateMachine stateMachine,
            MatchController matchController,
            GameUIController gameUIController,
            IGameStatsManager gameStatsManager,
            MonologService monologService,
            MatchSettingsHolder settingsHolder,
            ModifierService modifierService,
            AudioManager audioManager)
        {
            _stateMachine = stateMachine;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _gameStatsManager = gameStatsManager;
            _monologService = monologService;
            _settingsHolder = settingsHolder;
            _modifierService = modifierService;
            _audioManager = audioManager;
        }

        public async UniTask EnterState()
        {
            _gameUIController.ShowCloseButton();

            // Open hand — attract dice
            await _matchController.SetPlayerGesture(GestureType.OpenHand);
            await _matchController.MovePlayerDiceToHand();

            // Dice arrived — close hand
            await _matchController.SetPlayerGesture(GestureType.Fist);

            if (_gameUIController.ForfeitConfirmed)
            {
                await _stateMachine.Enter<ForfeitState>();
                return;
            }

            // Wait for first player action (Bless, Curse, or Roll)
            PlayerDiceAction action;
            try
            {
                action = await _gameUIController.WaitForPlayerRollAction(_matchController.PlayerLuck);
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

            DiceSkill skill = DiceSkill.None;

            if (action == PlayerDiceAction.Bless || action == PlayerDiceAction.Curse)
            {
                skill = action == PlayerDiceAction.Bless ? DiceSkill.Bless : DiceSkill.Curse;

                // Spend luck cost
                _matchController.SpendSkillCost(true, skill);
                _gameUIController.UpdateStats(
                    _matchController.PlayerHealth,
                    _matchController.PlayerLuck,
                    _matchController.EnemyHealth,
                    _matchController.EnemyLuck);

                // Play skill gesture + aura
                await _matchController.PlayPlayerSkillGesture(skill);

                // Record and apply the modifier
                _gameStatsManager.RecordSkillUsed(skill);
                if (skill == DiceSkill.Bless)
                {
                    _audioManager.PlaySound("Bless");
                    _matchController.ApplyBless(true);
                }
                else
                {
                    _audioManager.PlaySound("Curse");
                    _matchController.ApplyCurse(true);
                }

                await UniTask.Delay(MatchConstants.PlayerSkillDelayMs);

                // Skill abuse monolog
                await TryShowSkillAbuseMonolog(skill);

                // Check luck boundaries immediately after spending luck
                await LuckBoundaryHelper.CheckAndResetLuck(
                    _matchController, _gameUIController, _monologService, _settingsHolder.Current, true,
                    _modifierService, _settingsHolder.Current.DynamicModifierPool);

                // Reset hand aura but keep fist — dice aura persists until round end
                await _matchController.ResetPlayerAura();

                _gameUIController.UpdateStats(
                    _matchController.PlayerHealth,
                    _matchController.PlayerLuck,
                    _matchController.EnemyHealth,
                    _matchController.EnemyLuck
                );
            }

            _gameUIController.HideRollPanel();

            // Fist — shake dice
            await _matchController.SetPlayerGesture(GestureType.Fist);
            await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs);

            // Throw gesture
            _gameUIController.ShowPlayerDiceResults();
            await _matchController.SetPlayerGesture(GestureType.Throw);
            var results = await _matchController.ThrowPlayerDice(skill);
            _matchController.SetPlayerRollResult(results);

            // Apply special face effects (Skull/Heart/Luck) for both sides immediately
            _matchController.ApplySpecialFaces();

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            // Reset hand after throw
            await _matchController.SetPlayerGesture(GestureType.Idle);
            await _matchController.ResetPlayerAura();

            // Check if player rolled the lucky number — set flag before evaluating modifiers
            var playerSum = _matchController.GetPlayerRollSum();
            var luckyNum = _matchController.LuckyNumber;
            _gameStatsManager.Data.CurrentRound.PlayerRolledLucky = playerSum == luckyNum;
            _gameStatsManager.Data.CurrentRound.EnemyRolledLucky = false;

            await EvaluateModifiers();

            // Comment on player roll result
            if (playerSum == luckyNum)
            {
                await _monologService.ShowMonolog(MonologuePlace.LuckyNumber, _settingsHolder.Current, chance: 30);
            }
            else
            {
                var dist = System.Math.Abs(playerSum - luckyNum);
                if (dist < 3)
                    await _monologService.ShowMonolog(MonologuePlace.PlayerRollGood, _settingsHolder.Current, chance: RollMonologChance);
                else if (dist > 6)
                    await _monologService.ShowMonolog(MonologuePlace.PlayerRollBad, _settingsHolder.Current, chance: RollMonologChance);
            }

            await _stateMachine.Enter<EnemySkillsState>();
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

                if (HasDiceSetEffect(mod))
                    RemoveNormalDiceIcon();
            }

            if (newDynamic.Count > 0)
                _gameUIController.SetModifierData(_modifierService.RuntimeData);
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

        private async UniTask TryShowSkillAbuseMonolog(DiceSkill skill)
        {
            var match = _gameStatsManager.Data.CurrentMatch;
            var (count, place) = skill switch
            {
                DiceSkill.Bless => (match.BlessUsed, MonologuePlace.BlessAbuse),
                DiceSkill.Curse => (match.CurseUsed, MonologuePlace.CurseAbuse),
                _ => (0, MonologuePlace.Greeting) // won't trigger
            };

            if (count > SkillAbuseThreshold)
                await _monologService.ShowMonolog(place, _settingsHolder.Current, chance: SkillAbuseChance);
        }
    }
}
