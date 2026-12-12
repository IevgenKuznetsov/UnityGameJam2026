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
    public class AudioClipsHolder : ScriptableObject
    {
        [SerializeField] private List<MusicClipData> _musicClips = new List<MusicClipData>();
        [SerializeField] private List<SfxClipData> _sfxClips = new List<SfxClipData>();
        [SerializeField] private List<SfxGroupData> _sfxGroups = new List<SfxGroupData>();
        [SerializeField] private List<AudioPlayerConfig> _audioPlayerConfigs = new List<AudioPlayerConfig>();

        public List<MusicClipData> MusicClips => _musicClips;
        public List<SfxClipData> SfxClips => _sfxClips;
        public List<SfxGroupData> SfxGroups => _sfxGroups;
        public List<AudioPlayerConfig> AudioPlayerConfigs => _audioPlayerConfigs;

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
                foreach (var clip in holder._musicClips)
                    clipNames.Add(clip.Name);
                foreach (var clip in holder._sfxClips)
                    clipNames.Add(clip.Name);
                foreach (var group in holder._sfxGroups)
                    clipNames.Add(group.Name);
            }
            return clipNames;
        }
#endif

        [Serializable]
        public class AudioPlayerConfig
        {
            [SerializeField] private AudioType _audioType;
            [SerializeField] private int defaultSources;
            [SerializeField] private AudioMixerGroup audioMixerGroup;

            public AudioType AudioType => _audioType;
            public AudioMixerGroup AudioMixerGroup => audioMixerGroup;
            public int DefaultSources => defaultSources;
        }
    }
}
