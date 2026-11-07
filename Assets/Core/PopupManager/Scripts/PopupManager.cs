using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using VContainer;

namespace Core.PopupManager
{
    public class PopupManager : IPopupManager
    {
        private readonly UIContainer _uiContainer;
        private readonly PopupsHolder _popupsHolder;

        private readonly Dictionary<PopupType, AsyncOperationHandle<GameObject>> _handleCache = new();
        private readonly Dictionary<PopupType, GameObject> _activeInstances = new();
        
        public event Action<PopupType> OnShow;
        public event Action<PopupType> OnHide;

        [Inject]
        public PopupManager(PopupsHolder popupsHolder, UIContainer uiContainer)
        {
            _popupsHolder = popupsHolder;
            _uiContainer = uiContainer;
        }

        public async UniTask<T> ShowPopup<T>(PopupType popupType) where T : BasePopupView
        {
            if (!_handleCache.TryGetValue(popupType, out var handle))
            {
                var config = _popupsHolder.GetPopupConfig(popupType);
                handle = Addressables.LoadAssetAsync<GameObject>(config.PopupPrefab);
                await handle;
                _handleCache[popupType] = handle;
            }

            var instance = GameObject.Instantiate(handle.Result, _uiContainer.PopupCanvas.transform);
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

            if (_handleCache.TryGetValue(popupType, out var handle))
            {
                Addressables.Release(handle);
                _handleCache.Remove(popupType);
            }
            OnHide?.Invoke(popupType);
        }
    }
}