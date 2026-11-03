using System.Collections.Generic;
using UnityEngine;

namespace Core.AudioManager
{
    [CreateAssetMenu(fileName = "AudioClipsHolder", menuName = "Data/AudioClipsHolder")]
    public class AudioClipsHolder : ScriptableObject {
        [SerializeField] private Dictionary<string, AudioClipData> _audioClips = new Dictionary<string, AudioClipData>();
        
        public Dictionary<string, AudioClipData> AudioClips => _audioClips;

        public AudioClipData GetAudioClipData(string audioClipName) =>
            _audioClips.GetValueOrDefault(audioClipName);

        public List<AudioClipData> GetAudioClipDataByType(AudioType audioType)
        {
            var audioClipDataList = new List<AudioClipData>();
            foreach (var audioData in _audioClips)
            {
                if (audioData.Value.AudioType == audioType)
                    audioClipDataList.Add(audioData.Value);
            }
            return audioClipDataList;
        }
        
    }
}