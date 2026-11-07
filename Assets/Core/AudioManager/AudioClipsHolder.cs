using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Core.AudioManager
{
    [CreateAssetMenu(fileName = "AudioClipsHolder", menuName = "Data/AudioClipsHolder")]
    public class AudioClipsHolder : ScriptableObject {
        [SerializeField] private List<AudioClipData> _audioClips = new List<AudioClipData>();
        [SerializeField] private List<AudioPlayerConfig> _audioPlayerConfigs = new List<AudioPlayerConfig>();

        public List<AudioPlayerConfig> AudioPlayerConfigs => _audioPlayerConfigs;
        public List<AudioClipData> AudioClips => _audioClips;


#if UNITY_EDITOR
        public static List<string> GetAllClipNames()
        {
            var clipNames = new List<string>();
            var guids = AssetDatabase.FindAssets("t:AudioClipsHolder");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var holder = AssetDatabase.LoadAssetAtPath<AudioClipsHolder>(path);
                if (holder == null) continue;
                foreach (var clip in holder._audioClips)
                    clipNames.Add(clip.AudioClipName);
            }
            return clipNames;
        }
#endif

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