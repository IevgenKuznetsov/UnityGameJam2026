using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Random = UnityEngine.Random;

namespace Core.AudioManager
{
    [Serializable]
    public class AudioClipData
    {
        [SerializeField] private string _audioClipName;
        [SerializeField] private AssetReferenceT<AudioClip> _audioClipReference;
        [SerializeField] private AudioType _audioType;
        [SerializeField] private bool _loop = false;
        [SerializeField] private float _volume = 1.0f;
        [SerializeField] private bool _randomPitch = false;
        [SerializeField] private float _pitchVariance = 0f;
        
        public string AudioClipName => _audioClipName;
        public AssetReferenceT<AudioClip> AudioClipReference => _audioClipReference;
        public AudioType AudioType => _audioType;
        public bool Loop => _loop;
        public float Volume => _volume;
        
        public bool RandomPitch => _randomPitch;

        public float GetRandomPitch()
        {
            return (1f + Random.Range(-_pitchVariance, _pitchVariance));
        }
    }
}