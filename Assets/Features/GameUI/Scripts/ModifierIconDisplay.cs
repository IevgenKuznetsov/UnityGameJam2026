using DG.Tweening;
using Features.Modifiers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class ModifierIconDisplay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private GameObject _tooltip;
        [SerializeField] private TextMeshProUGUI _tooltipTitle;
        [SerializeField] private TextMeshProUGUI _tooltipDescription;

        private string _modifierId;

        public string ModifierId => _modifierId;

        public void Configure(ModifierConfig config)
        {
            _modifierId = config.Id;

            if (_icon != null && config.Icon != null)
                _icon.sprite = config.Icon;

            if (_tooltipTitle != null)
                _tooltipTitle.text = config.DisplayName;

            if (_tooltipDescription != null)
                _tooltipDescription.text = config.Description;

            if (_tooltip != null)
                _tooltip.SetActive(false);
        }

        public void PlayAppearAnimation()
        {
            transform.localScale = Vector3.zero;
            transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
        }

        public void PlayRemoveAnimation(System.Action onComplete)
        {
            transform.DOScale(Vector3.zero, 0.25f)
                .SetEase(Ease.InBack)
                .OnComplete(() => onComplete?.Invoke());
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_tooltip != null)
                _tooltip.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_tooltip != null)
                _tooltip.SetActive(false);
        }

        private void OnDisable()
        {
            if (_tooltip != null)
                _tooltip.SetActive(false);
        }
    }
}
