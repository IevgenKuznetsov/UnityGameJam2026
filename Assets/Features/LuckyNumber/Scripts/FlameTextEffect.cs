using TMPro;
using UnityEngine;

namespace Features.LuckyNumber
{
    public class FlameTextEffect : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private TMP_Text _text;

        [Header("Face Color")]
        [SerializeField] private Color _baseColor = new Color(1f, 0.4f, 0f);
        [SerializeField] private Color _peakColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private float _flickerSpeed = 4f;

        [Header("Vertex Gradient")]
        [SerializeField] private Color _topColor = new Color(1f, 0.9f, 0.3f);
        [SerializeField] private Color _bottomColor = new Color(1f, 0.15f, 0f);

        [Header("Glow Pulse")]
        [SerializeField] private float _glowPulseSpeed = 3f;
        [SerializeField] private float _glowMin = 0.2f;
        [SerializeField] private float _glowMax = 0.6f;
        [SerializeField] private float _glowOffset = -0.1f;

        [Header("Optional Light Flicker")]
        [SerializeField] private Light _light;
        [SerializeField] private float _lightBase = 1.5f;
        [SerializeField] private float _lightFlicker = 0.5f;

        private Material _mat;
        private float _noiseOffsetA;
        private float _noiseOffsetB;

        // TMP shader property IDs
        private static readonly int GlowPower = Shader.PropertyToID("_GlowPower");
        private static readonly int GlowOffset = Shader.PropertyToID("_GlowOffset");

        private void OnEnable()
        {
            _mat = _text.fontMaterial;

            // Random offsets so multiple instances don't flicker in sync
            _noiseOffsetA = Random.value * 100f;
            _noiseOffsetB = Random.value * 100f;

            // Apply vertex gradient once (bottom = fire base, top = bright tip)
            _text.colorGradient = new VertexGradient(
                _topColor, _topColor,
                _bottomColor, _bottomColor
            );

            // Set glow offset once
            _mat.SetFloat(GlowOffset, _glowOffset);
        }

        private void Update()
        {
            var time = Time.time;

            // Flicker face color using Perlin noise
            float colorNoise = Mathf.PerlinNoise(time * _flickerSpeed + _noiseOffsetA, 0f);
            _text.color = Color.Lerp(_baseColor, _peakColor, colorNoise);

            // Pulse glow intensity
            float glowNoise = Mathf.PerlinNoise(time * _glowPulseSpeed + _noiseOffsetB, 5f);
            _mat.SetFloat(GlowPower, Mathf.Lerp(_glowMin, _glowMax, glowNoise));

            // Light flicker (synced with color for cohesion)
            if (_light != null)
            {
                _light.intensity = _lightBase + colorNoise * _lightFlicker;
            }
        }

        private void OnDisable()
        {
            // Clean up per-instance material if needed
            _mat = null;
        }
    }
}
