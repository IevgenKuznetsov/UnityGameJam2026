using Features.Dices;
using Features.EnemyFace;
using Features.Gestures;
using Features.LuckyNumber;
using Features.MonologSystem;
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
        [SerializeField] private RollZoneManager _rollZoneManager;
        [SerializeField] private EnemyGestures _enemyGestures;
        [SerializeField] private PlayerGestures _playerGestures;
        [SerializeField] private EnemyFaceController _enemyFaceController;
        [SerializeField] private MonologBubble _monologBubble;
        [SerializeField] private Light _directionalLight;

        public Dice[] PlayerDice => _playerDice;
        public Dice[] EnemyDice => _enemyDice;
        public Transform PlayerHandTransform => _playerHandTransform;
        public Transform EnemyHandTransform => _enemyHandTransform;
        public Transform ThrowTarget => _throwTarget;
        public LuckyNumberDisplay LuckyNumberDisplay => _luckyNumberDisplay;
        public RollZoneManager RollZoneManager => _rollZoneManager;
        public EnemyGestures EnemyGestures => _enemyGestures;
        public PlayerGestures PlayerGestures => _playerGestures;
        public EnemyFaceController EnemyFaceController => _enemyFaceController;
        public MonologBubble MonologBubble => _monologBubble;
        public Light DirectionalLight => _directionalLight;
    }
}
