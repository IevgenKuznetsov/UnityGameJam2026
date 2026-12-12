using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class GameUIView : MonoBehaviour
    {
        [Header("Close Button")]
        [SerializeField] private Button _closeButton;

        public Action OnClose;

        [Header("Roll Panel")]
        [SerializeField] private GameObject _rollPanel;
        [SerializeField] private SkillButton _blessButton;
        [SerializeField] private SkillButton _curseButton;
        [SerializeField] private SkillButton _rollButton;

        [Header("Skill Panel")]
        [SerializeField] private GameObject _skillPanel;
        [SerializeField] private SkillButton[] _skillButtons;
        [SerializeField] private SkillButton _compareButton;

        [Header("Stats Panel")]
        [SerializeField] private TextMeshProUGUI _playerHealthText;
        [SerializeField] private TextMeshProUGUI _playerLuckText;
        [SerializeField] private TextMeshProUGUI _enemyHealthText;
        [SerializeField] private TextMeshProUGUI _enemyLuckText;

        [Header("Modifier Panel")]
        [SerializeField] private Transform _modifierPanel;
        [SerializeField] private ModifierIconDisplay _modifierIconPrefab;

        [Header("Dice Result Display")]
        [SerializeField] private GameObject _diceResultPanel;
        [SerializeField] private Image _playerDice1Image;
        [SerializeField] private Image _playerDice2Image;
        [SerializeField] private TextMeshProUGUI _playerSumText;
        [SerializeField] private Image _enemyDice1Image;
        [SerializeField] private Image _enemyDice2Image;
        [SerializeField] private TextMeshProUGUI _enemySumText;

        public GameObject RollPanel => _rollPanel;
        public SkillButton BlessButton => _blessButton;
        public SkillButton CurseButton => _curseButton;
        public SkillButton RollButton => _rollButton;

        public GameObject SkillPanel => _skillPanel;
        public SkillButton[] SkillButtons => _skillButtons;
        public SkillButton CompareButton => _compareButton;

        public TextMeshProUGUI PlayerHealthText => _playerHealthText;
        public TextMeshProUGUI PlayerLuckText => _playerLuckText;
        public TextMeshProUGUI EnemyHealthText => _enemyHealthText;
        public TextMeshProUGUI EnemyLuckText => _enemyLuckText;

        public Transform ModifierPanel => _modifierPanel;
        public ModifierIconDisplay ModifierIconPrefab => _modifierIconPrefab;

        public GameObject DiceResultPanel => _diceResultPanel;
        public Image PlayerDice1Image => _playerDice1Image;
        public Image PlayerDice2Image => _playerDice2Image;
        public TextMeshProUGUI PlayerSumText => _playerSumText;
        public Image EnemyDice1Image => _enemyDice1Image;
        public Image EnemyDice2Image => _enemyDice2Image;
        public TextMeshProUGUI EnemySumText => _enemySumText;

        private void OnEnable()
        {
            if (_closeButton != null)
                _closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDisable()
        {
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        public void SetCloseButtonVisible(bool visible)
        {
            if (_closeButton != null)
                _closeButton.gameObject.SetActive(visible);
        }

        private void HandleCloseClicked() => OnClose?.Invoke();
    }
}
