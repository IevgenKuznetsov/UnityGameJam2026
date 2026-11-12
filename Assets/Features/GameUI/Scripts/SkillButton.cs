using System;
using Features.GameLogic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class SkillButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private DiceSkill _skillType;

        [SerializeField] private GameObject _cost;
        [SerializeField] private TextMeshProUGUI _costText;

        [SerializeField] private TextMeshProUGUI _tooltipText;
        [SerializeField] private GameObject _tooltip;

        [SerializeField] private Color _skillEnabled;
        [SerializeField] private Color _skillDisabled;

        public DiceSkill SkillType => _skillType;

        public event Action OnClick;
        public event Action OnHoverEnter;
        public event Action OnHoverExit;

        private void OnEnable() =>
            _button.onClick.AddListener(HandleClick);

        private void OnDisable() =>
            _button.onClick.RemoveListener(HandleClick);

        public void Configure(DiceSkill skillType, int skillCost = 0, string skillDescription = null)
        {
            _skillType = skillType;

            if (_cost != null)
            {
                _cost.SetActive(skillCost > 0);
                if (_costText != null)
                    _costText.text = skillCost.ToString();
            }

            if (_tooltipText != null)
                _tooltipText.text = skillDescription ?? string.Empty;

            if (_tooltip != null)
                _tooltip.SetActive(false);
        }

        public void HideTooltip()
        {
            if (_tooltip != null)
                _tooltip.SetActive(false);
        }

        public void SetAvailability(bool skillAvailable)
        {
            _button.interactable = skillAvailable;

            if (_costText != null)
                _costText.color = skillAvailable ? _skillEnabled : _skillDisabled;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_tooltip != null)
                _tooltip.SetActive(true);

            OnHoverEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_tooltip != null)
                _tooltip.SetActive(false);

            OnHoverExit?.Invoke();
        }

        private void HandleClick()
        {
            OnClick?.Invoke();
        }
    }
}
