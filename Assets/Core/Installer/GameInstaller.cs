using Core.SceneManagement;
using Core.StateMachine.Scripts;
using VContainer;
using VContainer.Unity;

namespace Core.Installer
{
    public class GameInstaller : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneManagementService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<GameStateMachine>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
