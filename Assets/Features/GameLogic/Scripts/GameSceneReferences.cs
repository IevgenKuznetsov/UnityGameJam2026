using Features.Dices;
using Features.GameUI;
using Features.LuckyNumber;
using Features.RollZone;
using UnityEngine;

namespace Features.GameLogic
{
    public class GameSceneReferences : MonoBehaviour
    {
        [SerializeField] private Dice[] _playerDice;
        [SerializeField] private Dice[] _enemyDice;
        [SerializeField] private Transform _playerHandTransform;
        [SerializeField] private Transform _enemyHandTransform;
        [SerializeField] private Transform _throwTarget;
        [SerializeField] private LuckyNumberDisplay _luckyNumberDisplay;
        [SerializeField] private GameUIView _gameUIView;
        [SerializeField] private RollZoneManager _rollZoneManager;

        public Dice[] PlayerDice => _playerDice;
        public Dice[] EnemyDice => _enemyDice;
        public Transform PlayerHandTransform => _playerHandTransform;
        public Transform EnemyHandTransform => _enemyHandTransform;
        public Transform ThrowTarget => _throwTarget;
        public LuckyNumberDisplay LuckyNumberDisplay => _luckyNumberDisplay;
        public GameUIView GameUIView => _gameUIView;
        public RollZoneManager RollZoneManager => _rollZoneManager;
    }
}
