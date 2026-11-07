using System.Collections.Generic;
using UnityEngine;

namespace Features.RollZone
{
    public class RollZoneManager : MonoBehaviour
    {
        [SerializeField] private List<Collider> _colliders = new List<Collider>();
        private bool _enabled;
        private int _itemsInsideTrigger = 0;


        public void EnableRollZone(bool enable)
        {
            _enabled = enable;
            EnableColliders(false);
            _itemsInsideTrigger = 0;
        }

        private void EnableColliders(bool enable)
        {
            foreach (var collider in _colliders)
            {
                collider.enabled = enable;
            }
        }

        public void OnTriggerEnter(Collider other)
        {
            if (_enabled && _itemsInsideTrigger > 1)
                EnableColliders(true);
        }
    }
}