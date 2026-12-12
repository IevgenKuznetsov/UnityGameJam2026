using System.Collections.Generic;
using UnityEngine;

namespace Features.Gestures
{
    [CreateAssetMenu(fileName = "AuraSettings", menuName = "Data/AuraSettings")]
    public class AuraSettings : ScriptableObject
    {
        [SerializeField] private List<AuraPresetConfig> _presets = new List<AuraPresetConfig>();

        private Dictionary<AuraPreset, AuraPresetConfig> _lookup;

        public AuraPresetConfig Get(AuraPreset preset)
        {
            BuildLookup();
            return _lookup.TryGetValue(preset, out var config) ? config : _lookup[AuraPreset.Default];
        }

        private void BuildLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<AuraPreset, AuraPresetConfig>();
            foreach (var config in _presets)
                _lookup[config.Preset] = config;
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}