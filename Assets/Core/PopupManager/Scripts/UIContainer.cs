using UnityEngine;
using UnityEngine.EventSystems;

namespace Core.PopupManager
{
    public class UIContainer : MonoBehaviour
    {
        [SerializeField] private Canvas _overlayCanvas;
        [SerializeField] private Canvas _popupCanvas;
        [SerializeField] private Canvas _modularCanvas;
        [SerializeField] private EventSystem _eventSystem;
        
        public Canvas OverlayCanvas => _overlayCanvas;
        public Canvas PopupCanvas => _popupCanvas;
        public Canvas ModularCanvas => _modularCanvas;

        public void Awake()
        {
            DontDestroyOnLoad(this);

            DontDestroyOnLoad(_eventSystem.gameObject);
        }
    }
}