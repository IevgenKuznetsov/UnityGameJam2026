using System;
using UnityEngine;

namespace Core.PopupManager
{
    public abstract class BasePopupView : MonoBehaviour
    {
        public Action OnShow;
        public Action OnHide;
    }
}