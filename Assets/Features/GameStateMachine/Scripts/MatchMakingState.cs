using Core.AudioManager;
using Core.GameStatsManager;
using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MatchMakingState : IState
    {
        private const string GameScene = "GameScene";
        private const string DialogMusic = "Dialog";
        private const string BattleMusicPrefix = "Music_";

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;
        private readonly MatchSettingsHolder _settingsHolder;
        private readonly AudioManager _audioManager;
        private readonly MonologService _monologService;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly ModifierService _modifierService;

        private MatchSettings _matchSettings;

        [Inject]
        public MatchMakingState(
            IStateMachine stateMachine,
            ISceneManagementService sceneManagementService,
            MatchController matchController,
            GameUIController gameUIController,
            MatchSettingsHolder settingsHolder,
            AudioManager audioManager,
            MonologService monologService,
            IGameStatsManager gameStatsManager,
            ModifierService modifierService)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _matchController = matchController;
            _gameUIController = gameUIController;
            _settingsHolder = settingsHolder;
            _audioManager = audioManager;
            _monologService = monologService;
            _gameStatsManager = gameStatsManager;
            _modifierService = modifierService;
        }

        public async UniTask EnterState()
        {
            _matchSettings = _settingsHolder.SelectForMatch(_gameStatsManager.Data.LifetimeStats);

            await _sceneManagementService.LoadSceneAsync(GameScene);
            _audioManager.PlayMusic(DialogMusic);

            // GameplayScope in the loaded scene handles:
            // - Binding GameSceneReferences to MatchController
            // - Binding GameUIView to GameUIController
            // - Swapping the state machine resolver to the child scope

            _matchController.SetMatchSettings(_matchSettings);
            _matchController.LerpLightColor(_matchSettings.LightColor, 1f).Forget();
            _matchController.StartNewMatch();

            _gameStatsManager.ResetForNewGame();
            _gameStatsManager.Data.CurrentMatch.IsMatchInProgress = true;
            _gameStatsManager.Data.CurrentMatch.MatchConfigName = _matchSettings.name;
            _gameStatsManager.SnapshotVolumes(_audioManager);
            await _gameStatsManager.Save();

            _gameUIController.InitializeStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            

            var musicIndex = UnityEngine.Random.Range(1, 6);
            _audioManager.PlayMusic($"{BattleMusicPrefix}{musicIndex}");
            await _monologService.ShowMonolog(MonologuePlace.Greeting, _matchSettings);

            await ApplyMatchStartModifiers();

            await _stateMachine.Enter<EnemyRollState>();
        }

        private async UniTask ApplyMatchStartModifiers()
        {
            _modifierService.Reset();
            var lifetime = _gameStatsManager.Data.LifetimeStats;

            var modifiers = _modifierService.EvaluateMatchStart(
                _matchSettings.PersistentModifiers,
                _matchSettings.RandomModifierPool,
                _matchSettings.RandomModifierCount,
                lifetime);

            ModifierConfig normalDiceMod = null;

            foreach (var mod in modifiers)
            {
                if (!string.IsNullOrEmpty(mod.MonologId))
                    await _monologService.ShowMonolog(mod.MonologId);

                _modifierService.ActivateModifier(mod);
                _gameUIController.AddModifierIcon(mod);
                _gameStatsManager.Data.CurrentMatch.ActiveModifiers.Add(mod.Id);

                if (HasDiceSetEffect(mod))
                {
                    if (normalDiceMod != null)
                        _gameUIController.RemoveModifierIcon(normalDiceMod);
                }
                else if (IsNormalDiceModifier(mod))
                {
                    normalDiceMod = mod;
                }
            }

            // If a dice-set override is active, remove the NormalDice icon
            if (normalDiceMod != null && _modifierService.RuntimeData.HasDiceSetOverride)
                _gameUIController.RemoveModifierIcon(normalDiceMod);

            _matchController.SetModifierData(_modifierService.RuntimeData);
            _matchController.ApplyModifierStatDeltas();

            _gameUIController.SetModifierData(_modifierService.RuntimeData);
            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck);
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

        private static bool IsNormalDiceModifier(ModifierConfig config)
        {
            foreach (var effect in config.Effects)
            {
                if (effect is DiceSetEffect diceEffect && diceEffect.DiceSet == DiceSetType.Normal)
                    return true;
            }
            return false;
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
