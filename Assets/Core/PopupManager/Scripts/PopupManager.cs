using System;
using System.Collections.Generic;
using Core.Utils;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace Core.PopupManager
{
    public class PopupManager : IPopupManager
    {
        private const string AddressableScope = "PopupManager";

        private readonly UIContainer _uiContainer;
        private readonly PopupsHolder _popupsHolder;
        private readonly IAddressableService _addressableService;

        private readonly Dictionary<PopupType, GameObject> _activeInstances = new();

        public event Action<PopupType> OnShow;
        public event Action<PopupType> OnHide;

        [Inject]
        public PopupManager(IAddressableService addressableService, PopupsHolder popupsHolder, UIContainer uiContainer)
        {
            _addressableService = addressableService;
            _popupsHolder = popupsHolder;
            _uiContainer = uiContainer;
        }

        public async UniTask<T> ShowPopup<T>(PopupType popupType) where T : BasePopupView
        {
            var config = _popupsHolder.GetPopupConfig(popupType);
            var prefab = await _addressableService.LoadAsync<GameObject>(config.PopupPrefab, AddressableScope);

            var instance = GameObject.Instantiate(prefab, _uiContainer.PopupCanvas.transform);
            _activeInstances[popupType] = instance;
            OnShow?.Invoke(popupType);
            return instance.GetComponent<T>();
        }

        public void HidePopup(PopupType popupType)
        {
            if (_activeInstances.TryGetValue(popupType, out var instance))
            {
                GameObject.Destroy(instance);
                _activeInstances.Remove(popupType);
            }

            var config = _popupsHolder.GetPopupConfig(popupType);
            _addressableService.Release(config.PopupPrefab);

            OnHide?.Invoke(popupType);
        }
    }
}