using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Core.PopupManager
{
    [CreateAssetMenu(fileName = "PopupsHolder", menuName = "PopupsHolder")]
    public class PopupsHolder : ScriptableObject
    {
        [SerializeField] private List<PopupConfig> _popups;
        
        public List<PopupConfig> Popups => _popups;

        public PopupConfig GetPopupConfig(PopupType popupType)
        {
            for (int i = 0; i < _popups.Count; i++)
                if (_popups[i].PopupType == popupType)
                    return _popups[i];
            return null;
        }

        [Serializable]
        public class PopupConfig
        {
            [SerializeField] private PopupType _popupType;
            [SerializeField] private AssetReference _popupPrefab;
            
            public PopupType PopupType => _popupType;
            public AssetReference PopupPrefab => _popupPrefab;
        }
    }
}