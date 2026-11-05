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

        [Serializable]
        public class PopupConfig
        {
            [SerializeField] private PopupType _popupType;
            [SerializeField] private AssetReferenceT<PopupsHolder> _popupPrefab;
        }
    }
}