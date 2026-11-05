using UnityEngine;

namespace Core.PopupManager
{
    public class UIContainer : MonoBehaviour
    {
        [SerializeField] private Canvas _overlayCanvas;
        [SerializeField] private Canvas _popupCanvas;
        [SerializeField] private Canvas _modularCanvas;
        
        public Canvas OverlayCanvas => _overlayCanvas;
        public Canvas PopupCanvas => _popupCanvas;
        public Canvas ModularCanvas => _modularCanvas;
    }
}