using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.AudioManager
{
    [CreateAssetMenu(fileName = "AudioClipsHolder", menuName = "Data/AudioClipsHolder")]
    public class AudioClipsHolder : ScriptableObject {
        [SerializeField] private List<AudioClipData> _audioClips = new List<AudioClipData>();
        [SerializeField] private List<AudioPlayerConfig> _audioPlayerConfigs = new List<AudioPlayerConfig>();

        public List<AudioPlayerConfig> AudioPlayerConfigs => _audioPlayerConfigs;
        public List<AudioClipData> AudioClips => _audioClips;


        [Serializable]
        public class AudioPlayerConfig
        {
            [SerializeField] private AudioType _audioType;
            [SerializeField] private int defaultSources;
            [SerializeField] private bool preloadAudio;
            [SerializeField] private AudioMixerGroup audioMixerGroup;
            
            public AudioType AudioType => _audioType;
            public AudioMixerGroup AudioMixerGroup => audioMixerGroup;
            public int DefaultSources => defaultSources;
            public bool PreloadAudio => preloadAudio;
        }
        
    }
}