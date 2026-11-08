using Core.PopupManager;
using Core.SceneManagement;
using Core.StateMachine.Scripts;
using Core.Utils;
using Features.GameStateMachine.Scripts;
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

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneManagementService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AddressableService>(Lifetime.Singleton).AsImplementedInterfaces();
            BindAudio(builder);
            BindPopups(builder);
            BindStateMachine(builder);
        }

        private void BindAudio(IContainerBuilder builder)
        {
            builder.RegisterInstance(_audioManager).AsSelf().AsImplementedInterfaces();
        }

        private static void BindStateMachine(IContainerBuilder builder)
        {
            builder.Register<GameStateMachine>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<InitState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MainMenuState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<MatchMakingState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<PlayerRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EnemyRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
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
