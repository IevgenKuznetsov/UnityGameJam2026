using Core.SceneManagement;
using Core.StateMachine.Scripts;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Core.Installer
{
    public class CoreScope : LifetimeScope
    {
        [SerializeField] private AudioManager.AudioManager _audioManager;
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneManagementService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.RegisterInstance(_audioManager).AsImplementedInterfaces();
            builder.Register<GameStateMachine>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
