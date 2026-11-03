using System.Collections.Generic;
using UnityEngine;

namespace Core.AudioManager
{
    [CreateAssetMenu(fileName = "AudioClipsHolder", menuName = "Data/AudioClipsHolder")]
    public class AudioClipsHolder : ScriptableObject {
        [SerializeField] private List<AudioClipData> _audioClips = new List<AudioClipData>();
        [SerializeField] private Dictionary<AudioType, int> _sourcesCount = new Dictionary<AudioType, int>();

        public Dictionary<AudioType, int> SourcesCount => _sourcesCount;
        public List<AudioClipData> AudioClips => _audioClips;

        
        
        
    }
}