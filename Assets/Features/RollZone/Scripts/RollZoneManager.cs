using System.Collections.Generic;
using UnityEngine;

namespace Features.RollZone
{
    public class RollZoneManager : MonoBehaviour
    {
        [SerializeField] private List<Collider> _colliders = new List<Collider>();

        private bool _enabled;
        private int _itemsInsideTrigger;
        private int _expectedDiceCount;

        /// <summary>
        /// Call before a throw: disables wall colliders so dice can enter freely.
        /// </summary>
        public void PrepareForThrow(int diceCount)
        {
            _expectedDiceCount = diceCount;
            _itemsInsideTrigger = 0;
            _enabled = true;
            EnableColliders(false);
        }

        /// <summary>
        /// Call to fully disable the zone (e.g. between rounds).
        /// </summary>
        public void DisableZone()
        {
            _enabled = false;
            _itemsInsideTrigger = 0;
            EnableColliders(false);
        }

        private void EnableColliders(bool enable)
        {
            foreach (var collider in _colliders)
            {
                collider.enabled = enable;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_enabled) return;

            _itemsInsideTrigger++;

            if (_itemsInsideTrigger >= _expectedDiceCount)
            {
                EnableColliders(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_enabled) return;

            _itemsInsideTrigger = Mathf.Max(0, _itemsInsideTrigger - 1);
        }
    }
}
