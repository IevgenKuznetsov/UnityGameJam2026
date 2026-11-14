using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Random = UnityEngine.Random;

namespace Core.AudioManager
{
    [Serializable]
    public class MusicClipData
    {
        [SerializeField] private string _name;
        [SerializeField] private AssetReference _clipReference;

        public string Name => _name;
        public AssetReference ClipReference => _clipReference;
    }

    [Serializable]
    public class SfxClipData
    {
        [SerializeField] private string _name;
        [SerializeField] private AssetReference _clipReference;
        [SerializeField] private bool _loop;
        [SerializeField] private bool _randomPitch;
        [SerializeField] private float _pitchVariance;
        [SerializeField] private AudioType _audioType = AudioType.Sfx;
        [SerializeField] [Range(0.1f, 2f)] private float _baseVolume = 1f;

        public string Name => _name;
        public AssetReference ClipReference => _clipReference;
        public bool Loop => _loop;
        public bool RandomPitch => _randomPitch;
        public AudioType PlayerType => _audioType;
        public float BaseVolume => _baseVolume;

        public float GetRandomPitch()
        {
            return 1f + Random.Range(-_pitchVariance, _pitchVariance);
        }
    }

    [Serializable]
    public class SfxGroupData
    {
        [SerializeField] private string _name;
        [SerializeField] private List<AssetReference> _clipReferences = new List<AssetReference>();
        [SerializeField] private bool _loop;
        [SerializeField] private bool _randomPitch;
        [SerializeField] private float _pitchVariance;
        [SerializeField] private AudioType _audioType = AudioType.Sfx;

        public string Name => _name;
        public List<AssetReference> ClipReferences => _clipReferences;
        public bool Loop => _loop;
        public bool RandomPitch => _randomPitch;
        public AudioType PlayerType => _audioType;

        public float GetRandomPitch()
        {
            return 1f + Random.Range(-_pitchVariance, _pitchVariance);
        }
    }
}
