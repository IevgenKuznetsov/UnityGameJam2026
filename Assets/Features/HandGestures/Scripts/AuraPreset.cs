using System;
using System.Collections.Generic;
using UnityEngine;

namespace Features.Gestures
{
    public enum AuraPreset
    {
        Default,
        Bless,
        Curse,
        Reroll,
        Kick,
    }

    [Serializable]
    public class AuraPresetConfig
    {
        [SerializeField] private AuraPreset _preset;
        [ColorUsage(true, true)]
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private float _intensity = 1f;

        public AuraPreset Preset => _preset;
        public Color Color => _color;
        public float Intensity => _intensity;
    }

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
