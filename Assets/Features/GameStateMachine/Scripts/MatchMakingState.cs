using Core.SceneManagement;
using Core.StateMachine;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using Features.GameUI;
using UnityEngine;
using VContainer;

namespace Features.GameStateMachine.Scripts
{
    public class MatchMakingState : IState
    {
        private const string GameScene = "GameScene";

        private readonly IStateMachine _stateMachine;
        private readonly MatchController _matchController;
        private readonly GameUIController _gameUIController;
        private readonly ISceneManagementService _sceneManagementService;

        [Inject]
        public MatchMakingState(
            IStateMachine stateMachine,
            ISceneManagementService sceneManagementService,
            MatchController matchController,
            GameUIController gameUIController)
        {
            _stateMachine = stateMachine;
            _sceneManagementService = sceneManagementService;
            _matchController = matchController;
            _gameUIController = gameUIController;
        }

        public async UniTask EnterState()
        {
            await _sceneManagementService.LoadSceneAsync(GameScene);

            var refs = Object.FindFirstObjectByType<GameSceneReferences>();
            Debug.Assert(refs != null, "GameSceneReferences not found in GameScene");

            _matchController.Bind(refs);
            _gameUIController.Bind(refs.GameUIView);
            _matchController.StartNewMatch();

            _gameUIController.UpdateStats(
                _matchController.PlayerHealth,
                _matchController.PlayerLuck,
                _matchController.EnemyHealth,
                _matchController.EnemyLuck
            );

            await _stateMachine.Enter<EnemyRollState>();
        }

        public UniTask ExitState()
        {
            return UniTask.CompletedTask;
        }
    }
}
