using Core.PopupManager;
using Core.SceneManagement;
using Core.StateMachine.Scripts;
using Core.Utils;
using Features.GameLogic;
using Features.GameStateMachine.Scripts;
using Features.GameUI;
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
        [SerializeField] private MatchSettings _matchSettings;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneManagementService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AddressableService>(Lifetime.Singleton).AsImplementedInterfaces();
            BindAudio(builder);
            BindPopups(builder);
            BindGameplay(builder);
            BindStateMachine(builder);
        }

        private void BindAudio(IContainerBuilder builder)
        {
            builder.RegisterInstance(_audioManager).AsSelf().AsImplementedInterfaces();
        }

        private void BindGameplay(IContainerBuilder builder)
        {
            builder.RegisterInstance(_matchSettings).AsSelf();
            builder.Register<MatchController>(Lifetime.Singleton).AsSelf();
            builder.Register<GameUIController>(Lifetime.Singleton).AsSelf();
        }

        private void BindStateMachine(IContainerBuilder builder)
        {
            builder.Register<GameStateMachine>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<InitState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MainMenuState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MatchMakingState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<PlayerRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EnemyRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EnemySkillsState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<PlayerSkillsState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<RoundFinishState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EndOfMatchState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
        }

        private void BindPopups(IContainerBuilder builder)
        {
            builder.RegisterInstance(_uiContainer).AsSelf();
            builder.RegisterInstance(_popupsHolder).AsSelf();
            builder.Register<PopupManager.PopupManager>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<MainMenuController>(Lifetime.Singleton).AsSelf();
            builder.Register<SettingsMenuController>(Lifetime.Singleton).AsSelf();
        }
    }
}
