using Core.AudioManager;
using Core.StateMachine;
using Features.GameStateMachine.Scripts;
using Features.GameUI;
using Features.MonologSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Features.GameLogic
{
    public class GameplayScope : LifetimeScope
    {
        [SerializeField] private GameSceneReferences _gameSceneReferences;
        [SerializeField] private GameUIView _gameUIView;

        private IStateMachine _stateMachine;
        private MatchController _matchController;
        private GameUIController _gameUIController;
        private IObjectResolver _parentResolver;
        private AudioManager _audioManager;
        private MonologService _monologService;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_gameSceneReferences);
            builder.RegisterInstance(_gameUIView);
            
            builder.Register<EnemyRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<PlayerRollState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EnemySkillsState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<PlayerSkillsState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<RoundFinishState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<EndOfMatchState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<ForfeitState>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
        }

        protected override void Awake()
        {
            base.Awake();

            _parentResolver = Parent.Container;
            _stateMachine = Container.Resolve<IStateMachine>();
            _matchController = Container.Resolve<MatchController>();
            _gameUIController = Container.Resolve<GameUIController>();
            _audioManager = Container.Resolve<AudioManager>();

            _stateMachine.SetResolver(Container);
            _gameUIController.Bind(_gameUIView, _gameSceneReferences.PlayerDice[0].Art, _gameSceneReferences.EnemyDice[0].Art);
            _matchController.Bind(_gameSceneReferences, _gameUIController,_audioManager);

            _monologService = Container.Resolve<MonologService>();
            _monologService.Bind(_gameSceneReferences.MonologBubble, _gameSceneReferences.EnemyFaceController);
        }

        protected override void OnDestroy()
        {
            _monologService?.Unbind();
            _gameUIController?.Unbind();
            _matchController?.Unbind();
            _stateMachine?.SetResolver(_parentResolver);
            base.OnDestroy();
        }
    }
}
