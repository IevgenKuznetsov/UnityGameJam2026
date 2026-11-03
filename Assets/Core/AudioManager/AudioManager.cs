using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using VContainer;

namespace Core.AudioManager
{
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioClipsHolder _audioClipsHolder;
        [SerializeField] private AudioMixerGroup _audioMixerGroup;
        
        private Dictionary<string, AudioClipData> _audioSettings = new Dictionary<string, AudioClipData>();
        private Dictionary<AudioType, AudioPlayer> _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
        private Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();
        private bool _isInitialized;

        [Inject]
        public void Construct()
        {
            InitializeAsync().Forget();
        }

        private async UniTask InitializeAsync()
        {
            _isInitialized = false;

            await UniTask.WhenAll(
                CreateAudioPlayers(),
                PreloadAudioFiles());
            
            _isInitialized = true;
        }

        public void ChangeVolume(float volume, AudioType audioType)
        {
            _audioPlayers[audioType].SetVolume(volume);
        }
        
        
        
        public void PlaySound(string audioName)
        {
            var audioSettings = _audioSettings[audioName];
            var audioClip = _audioClips[audioName];
            _audioPlayers[audioSettings.AudioType].PlaySound(audioClip, audioSettings);
        }

        public void PlayMusic(string audioName)
        {
            var audioClip = _audioClips[audioName];
            _audioPlayers[AudioType.Music].PlaySound(audioClip, _audioSettings[audioName]);
        }

        private async UniTask PreloadAudioFiles()
        {
            foreach (var clipSettings in _audioClipsHolder.AudioClips)
            {
                var loadOperation = Addressables.LoadAssetAsync<AudioClip>(clipSettings.AudioClipReference);
                await loadOperation;
                _audioClips.Add(clipSettings.AudioClipName, loadOperation.Result);
                _audioSettings.Add(clipSettings.AudioClipName, clipSettings);
            }
        }

        private async UniTask CreateAudioPlayers()
        {
            _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
            foreach (var playerConfig in _audioClipsHolder.SourcesCount)
            {
                if (playerConfig.Value <= 0)
                    continue;

                var player = this.AddComponent<AudioPlayer>();
                player.Initialize(playerConfig.Value);
                _audioPlayers.Add(playerConfig.Key, player);
            }
        }
    }
}
