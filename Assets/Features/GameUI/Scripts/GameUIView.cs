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
    }
}
