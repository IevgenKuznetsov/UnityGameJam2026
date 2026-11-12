using System;
using UnityEngine;

namespace Features.Gestures
{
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
}