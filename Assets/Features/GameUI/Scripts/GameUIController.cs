using System;
using Cysharp.Threading.Tasks;
using Features.GameLogic;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class GameUIController
    {
        private GameUIView _view;
        private UniTaskCompletionSource<PlayerDiceAction> _rollActionSource;
        private UniTaskCompletionSource<PlayerSkillChoice> _skillChoiceSource;
        private DiceModifier _selectedModifier;

        public void Bind(GameUIView view)
        {
            _view = view;
            _view.BlessButton.onClick.AddListener(OnBlessClicked);
            _view.CurseButton.onClick.AddListener(OnCurseClicked);
            _view.RollButton.onClick.AddListener(OnRollClicked);
            _view.CompareButton.onClick.AddListener(OnCompareClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                var index = i;
                _view.SkillButtons[i].onClick.AddListener(() => OnSkillClicked(index));
            }

            HideRollPanel();
            HideSkillPanel();
        }

        public void Unbind()
        {
            if (_view == null) return;

            _view.BlessButton.onClick.RemoveListener(OnBlessClicked);
            _view.CurseButton.onClick.RemoveListener(OnCurseClicked);
            _view.RollButton.onClick.RemoveListener(OnRollClicked);
            _view.CompareButton.onClick.RemoveListener(OnCompareClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                _view.SkillButtons[i].onClick.RemoveAllListeners();
            }

            _rollActionSource?.TrySetCanceled();
            _skillChoiceSource?.TrySetCanceled();
            _view = null;
        }

        public async UniTask<DiceModifier> WaitForPlayerRollAction()
        {
            _selectedModifier = DiceModifier.None;
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(true);
            _view.CurseButton.gameObject.SetActive(true);
            _view.RollButton.gameObject.SetActive(true);

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            var action = await _rollActionSource.Task;

            // If Bless/Curse was selected, wait for Roll
            if (action != PlayerDiceAction.Roll)
            {
                _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
                await _rollActionSource.Task;
            }

            return _selectedModifier;
        }

        public async UniTask<PlayerSkillChoice> WaitForPlayerSkillChoice()
        {
            _view.SkillPanel.SetActive(true);

            _skillChoiceSource = new UniTaskCompletionSource<PlayerSkillChoice>();
            return await _skillChoiceSource.Task;
        }

        public void HideRollPanel()
        {
            if (_view != null)
                _view.RollPanel.SetActive(false);
        }

        public void HideSkillPanel()
        {
            if (_view != null)
                _view.SkillPanel.SetActive(false);
        }

        public void UpdateStats(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck)
        {
            if (_view == null) return;
            _view.PlayerHealthText.text = playerHealth.ToString();
            _view.PlayerLuckText.text = playerLuck.ToString();
            _view.EnemyHealthText.text = enemyHealth.ToString();
            _view.EnemyLuckText.text = enemyLuck.ToString();
        }

        private void OnBlessClicked()
        {
            _selectedModifier = DiceModifier.Bless;
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _rollActionSource?.TrySetResult(PlayerDiceAction.Bless);
        }

        private void OnCurseClicked()
        {
            _selectedModifier = DiceModifier.Curse;
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _rollActionSource?.TrySetResult(PlayerDiceAction.Curse);
        }

        private void OnRollClicked()
        {
            _rollActionSource?.TrySetResult(PlayerDiceAction.Roll);
        }

        private void OnSkillClicked(int index)
        {
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Skill(index));
        }

        private void OnCompareClicked()
        {
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Compare());
        }
    }
}
