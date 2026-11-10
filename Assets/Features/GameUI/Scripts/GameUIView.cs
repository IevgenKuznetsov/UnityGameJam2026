using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class GameUIView : MonoBehaviour
    {
        [Header("Roll Panel")]
        [SerializeField] private GameObject _rollPanel;
        [SerializeField] private Button _blessButton;
        [SerializeField] private Button _curseButton;
        [SerializeField] private Button _rollButton;

        [Header("Skill Panel")]
        [SerializeField] private GameObject _skillPanel;
        [SerializeField] private Button[] _skillButtons;
        [SerializeField] private Button _compareButton;

        [Header("Stats Panel")]
        [SerializeField] private TextMeshProUGUI _playerHealthText;
        [SerializeField] private TextMeshProUGUI _playerLuckText;
        [SerializeField] private TextMeshProUGUI _enemyHealthText;
        [SerializeField] private TextMeshProUGUI _enemyLuckText;

        [Header("Dice Result Display")]
        [SerializeField] private GameObject _diceResultPanel;
        [SerializeField] private TextMeshProUGUI _playerDice1Text;
        [SerializeField] private TextMeshProUGUI _playerDice2Text;
        [SerializeField] private TextMeshProUGUI _playerSumText;
        [SerializeField] private TextMeshProUGUI _enemyDice1Text;
        [SerializeField] private TextMeshProUGUI _enemyDice2Text;
        [SerializeField] private TextMeshProUGUI _enemySumText;

        public GameObject RollPanel => _rollPanel;
        public Button BlessButton => _blessButton;
        public Button CurseButton => _curseButton;
        public Button RollButton => _rollButton;

        public GameObject SkillPanel => _skillPanel;
        public Button[] SkillButtons => _skillButtons;
        public Button CompareButton => _compareButton;

        public TextMeshProUGUI PlayerHealthText => _playerHealthText;
        public TextMeshProUGUI PlayerLuckText => _playerLuckText;
        public TextMeshProUGUI EnemyHealthText => _enemyHealthText;
        public TextMeshProUGUI EnemyLuckText => _enemyLuckText;

        public GameObject DiceResultPanel => _diceResultPanel;
        public TextMeshProUGUI PlayerDice1Text => _playerDice1Text;
        public TextMeshProUGUI PlayerDice2Text => _playerDice2Text;
        public TextMeshProUGUI PlayerSumText => _playerSumText;
        public TextMeshProUGUI EnemyDice1Text => _enemyDice1Text;
        public TextMeshProUGUI EnemyDice2Text => _enemyDice2Text;
        public TextMeshProUGUI EnemySumText => _enemySumText;
    }
}
