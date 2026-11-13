using Core.GameStatsManager;
using Core.PopupManager;
using Core.SceneManagement;
using Core.StateMachine.Scripts;
using Core.Utils;
using Features.GameLogic;
using Features.GameStateMachine.Scripts;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;
using Features.Popups.ConfirmPopup;
using Features.Popups.MainMenuPopup;
using Features.Popups.SettingsMenuPopup;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Core.Installer
{
    public class GameScope : LifetimeScope
    {
        [SerializeField] private Core.AudioManager.AudioManager _audioManager;
        [SerializeField] private PopupsHolder _popupsHolder;
        [SerializeField] private UIContainer _uiContainer;
        [SerializeField] private MatchSettingsHolder _matchSettingsHolder;
        [SerializeField] private SkillDescriptions _skillDescriptions;
        [SerializeField] private MonologConfig _monologConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneManagementService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AddressableService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<GameStatsManager.GameStatsManager>(Lifetime.Singleton).AsImplementedInterfaces();
            BindAudio(builder);
            BindPopups(builder);
            builder.RegisterInstance(_matchSettingsHolder);
            builder.RegisterInstance(_skillDescriptions);
            BindGameplay(builder);
            BindStateMachine(builder);
        }

        private void BindAudio(IContainerBuilder builder)
        {
            builder.RegisterInstance(_audioManager).AsSelf().AsImplementedInterfaces();
        }

        private void BindGameplay(IContainerBuilder builder)
        {
            builder.Register<MatchController>(Lifetime.Singleton).AsSelf();
            builder.Register<GameUIController>(Lifetime.Singleton).AsSelf();
            builder.RegisterInstance(_monologConfig);
            builder.Register<MonologService>(Lifetime.Singleton).AsSelf();
            builder.Register<ModifierService>(Lifetime.Singleton).AsSelf();
        }

        private static void BindStateMachine(IContainerBuilder builder)
        {
            builder.Register<GameStateMachine>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<InitState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MainMenuState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MatchMakingState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<ContinueMatchState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            // Gameplay states (EnemyRollState, PlayerRollState, etc.) are registered
            // in GameplayScope — the child scope living in GameScene.
        }

        private void BindPopups(IContainerBuilder builder)
        {
            builder.RegisterInstance(_uiContainer).AsSelf();
            builder.RegisterInstance(_popupsHolder).AsSelf();
            builder.Register<PopupManager.PopupManager>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<MainMenuController>(Lifetime.Singleton).AsSelf();
            builder.Register<SettingsMenuController>(Lifetime.Singleton).AsSelf();
            builder.Register<ConfirmPopupController>(Lifetime.Singleton).AsSelf();
        }
    }
}
