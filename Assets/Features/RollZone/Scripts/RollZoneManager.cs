using System.Collections.Generic;
using UnityEngine;

namespace Features.RollZone
{
    public class RollZoneManager : MonoBehaviour
    {
        [SerializeField] private List<Collider> _colliders = new List<Collider>();
        [SerializeField] private string _diceTag = "Dice";

        private bool _active;
        private int _diceInsideTrigger;
        private int _expectedDiceCount;

        /// <summary>
        /// Call before a throw: disables wall colliders so dice can fly in freely.
        /// Once all expected dice enter the trigger zone, walls re-enable to contain them.
        /// </summary>
        public void PrepareForThrow(int diceCount)
        {
            _expectedDiceCount = diceCount;
            _diceInsideTrigger = 0;
            _active = true;
            SetCollidersEnabled(false);
        }

        /// <summary>
        /// Enables wall colliders immediately — use when dice are already inside the zone
        /// (e.g. Reroll, KickTable) and OnTriggerEnter won't fire again.
        /// </summary>
        public void EnableZone()
        {
            _active = true;
            SetCollidersEnabled(true);
        }

        /// <summary>
        /// Call after dice have settled: disables wall colliders so dice can be
        /// moved out freely (e.g. back to hand for next round).
        /// </summary>
        public void DisableZone()
        {
            _active = false;
            _diceInsideTrigger = 0;
            SetCollidersEnabled(false);
        }

        private void SetCollidersEnabled(bool enable)
        {
            foreach (var col in _colliders)
                col.enabled = enable;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_active) return;
            if (!other.CompareTag(_diceTag)) return;

            _diceInsideTrigger++;

            if (_diceInsideTrigger >= _expectedDiceCount)
                SetCollidersEnabled(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_active) return;
            if (!other.CompareTag(_diceTag)) return;

            _diceInsideTrigger = Mathf.Max(0, _diceInsideTrigger - 1);
        }
    }
}
